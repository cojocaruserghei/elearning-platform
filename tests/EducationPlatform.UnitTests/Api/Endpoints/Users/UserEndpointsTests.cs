using System.Text.Json;
using EducationPlatform.Api.Endpoints.Users;
using EducationPlatform.Api.Endpoints.Users.DTO;
using EducationPlatform.Application.Identity.UseCases.Commands.UnlockUser;
using EducationPlatform.Application.Identity.UseCases.Commands.UpdateUserRoles;
using EducationPlatform.Application.Identity.UseCases.Commands.UpdateUserStatus;
using EducationPlatform.Application.Identity.UseCases.Queries.GetCurrentUser;
using EducationPlatform.Application.Identity.UseCases.Queries.ListUsers;
using EducationPlatform.UnitTests.Api.Endpoints.Identity;
using EducationPlatform.UnitTests.Application.Identity;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;

namespace EducationPlatform.UnitTests.Api.Endpoints.Users;

public sealed class UserEndpointsTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly Guid UserId = Guid.NewGuid();

    private readonly Mock<ISender> sender = new();

    // 005 Gap 5: business-rule failures are 403 or 409 ProblemDetails, not 400.
    [Theory]
    [InlineData(UpdateUserRolesError.CannotChangeOwnRoles, StatusCodes.Status403Forbidden)]
    [InlineData(UpdateUserRolesError.LastActiveAdmin, StatusCodes.Status409Conflict)]
    [InlineData(UpdateUserRolesError.ConcurrentChange, StatusCodes.Status409Conflict)]
    [InlineData(UpdateUserRolesError.UnknownRole, StatusCodes.Status400BadRequest)]
    public async Task UpdateRoles_RuleFailure_ReturnsProblemDetails(UpdateUserRolesError error, int status)
    {
        sender.Setup(x => x.Send(It.IsAny<UpdateUserRolesCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(UpdateUserRolesResult.Failure(error));
        var endpoint = Create<UpdateUserRolesEndpoint>();

        await endpoint.HandleAsync(new UpdateUserRolesRequest { Id = UserId, Roles = ["Teacher"] }, CancellationToken.None);

        var problem = await IdentityEndpointsTests.ReadProblemAsync(endpoint.HttpContext);
        Assert.Equal(status, endpoint.HttpContext.Response.StatusCode);
        Assert.Equal(status, problem.Status);
        Assert.False(string.IsNullOrEmpty(problem.Title));
    }

    [Theory]
    [InlineData(UpdateUserRolesError.UserNotFound, StatusCodes.Status404NotFound)]
    [InlineData(UpdateUserRolesError.Forbidden, StatusCodes.Status403Forbidden)]
    public async Task UpdateRoles_NotFoundOrForbidden_ReturnsTheStatus(UpdateUserRolesError error, int status)
    {
        sender.Setup(x => x.Send(It.IsAny<UpdateUserRolesCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(UpdateUserRolesResult.Failure(error));
        var endpoint = Create<UpdateUserRolesEndpoint>();

        await endpoint.HandleAsync(new UpdateUserRolesRequest { Id = UserId, Roles = ["Teacher"] }, CancellationToken.None);

        Assert.Equal(status, endpoint.HttpContext.Response.StatusCode);
    }

    [Fact]
    public async Task UpdateRoles_Success_ReturnsTheUserWithStoredRoles()
    {
        sender.Setup(x => x.Send(
                It.Is<UpdateUserRolesCommand>(command => command.UserId == UserId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(UpdateUserRolesResult.Success(IdentityTestData.Account(UserId, roles: ["Teacher"])));
        var endpoint = Create<UpdateUserRolesEndpoint>();

        await endpoint.HandleAsync(new UpdateUserRolesRequest { Id = UserId, Roles = ["teacher"] }, CancellationToken.None);

        var response = JsonSerializer.Deserialize<UserResponse>(
            await IdentityEndpointsTests.ReadBodyAsync(endpoint.HttpContext),
            Json)!;
        Assert.Equal(UserId, response.Id);
        Assert.Equal(["Teacher"], response.Roles);
        Assert.Equal("Test User", response.DisplayName);
    }

    [Theory]
    [InlineData(UpdateUserStatusError.CannotDeactivateSelf, StatusCodes.Status403Forbidden)]
    [InlineData(UpdateUserStatusError.LastActiveAdmin, StatusCodes.Status409Conflict)]
    [InlineData(UpdateUserStatusError.ConcurrentChange, StatusCodes.Status409Conflict)]
    public async Task UpdateStatus_RuleFailure_ReturnsProblemDetails(UpdateUserStatusError error, int status)
    {
        sender.Setup(x => x.Send(It.IsAny<UpdateUserStatusCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(UpdateUserStatusResult.Failure(error));
        var endpoint = Create<UpdateUserStatusEndpoint>();

        await endpoint.HandleAsync(new UpdateUserStatusRequest { Id = UserId, IsActive = false }, CancellationToken.None);

        var problem = await IdentityEndpointsTests.ReadProblemAsync(endpoint.HttpContext);
        Assert.Equal(status, problem.Status);
    }

    [Fact]
    public async Task Unlock_Success_Returns204()
    {
        sender.Setup(x => x.Send(new UnlockUserCommand(UserId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(UnlockUserResult.Success());
        var endpoint = Create<UnlockUserEndpoint>();

        await endpoint.HandleAsync(new UserIdRequest { Id = UserId }, CancellationToken.None);

        Assert.Equal(StatusCodes.Status204NoContent, endpoint.HttpContext.Response.StatusCode);
    }

    [Fact]
    public async Task List_PassesTheFilterAndReturnsThePage()
    {
        sender.Setup(x => x.Send(
                new ListUsersQuery("ana", "Teacher", "active", 2, 10),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(ListUsersResult.Success([IdentityTestData.Account(UserId, roles: ["Teacher"])], 11, 2, 10));
        var endpoint = Create<ListUsersEndpoint>();

        await endpoint.HandleAsync(
            new ListUsersRequest { Search = "ana", Role = "Teacher", Status = "active", Page = 2, PageSize = 10 },
            CancellationToken.None);

        var response = JsonSerializer.Deserialize<UserListResponse>(
            await IdentityEndpointsTests.ReadBodyAsync(endpoint.HttpContext),
            Json)!;
        Assert.Equal(UserId, Assert.Single(response.Items).Id);
        Assert.Equal(11, response.TotalCount);
        Assert.Equal(2, response.TotalPages);
        Assert.Equal(2, response.Page);
    }

    // The frontend's CurrentUser type reads these fields (features/auth/types.ts).
    [Fact]
    public async Task CurrentUser_ReturnsTheSameShapeAsBefore_PlusTheAvatarAndLanguage()
    {
        sender.Setup(x => x.Send(It.IsAny<GetCurrentUserQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetCurrentUserResult.Success(IdentityTestData.Account(UserId, roles: ["Student"])));
        var endpoint = Create<GetCurrentUserEndpoint>();

        await endpoint.HandleAsync(CancellationToken.None);

        using var document = JsonDocument.Parse(await IdentityEndpointsTests.ReadBodyAsync(endpoint.HttpContext));
        // The app writes camelCase; the test factory keeps the C# names.
        var names = document.RootElement.EnumerateObject()
            .Select(property => property.Name.ToLowerInvariant())
            .Order();
        // 014 adds avatarUrl and preferredLanguage.
        Assert.Equal(
            ["avatarurl", "displayname", "email", "emailconfirmed", "id", "preferredlanguage", "roles", "username"],
            names);
    }

    private TEndpoint Create<TEndpoint>()
        where TEndpoint : class, IEndpoint
    {
        var endpoint = EducationPlatform.UnitTests.Api.Endpoints.Profiles.TestAvatarUrls.Endpoint<TEndpoint>(sender.Object);
        ((BaseEndpoint)(object)endpoint).HttpContext.Response.Body = new MemoryStream();
        return endpoint;
    }
}

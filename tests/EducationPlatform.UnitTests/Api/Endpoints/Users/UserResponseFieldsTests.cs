using EducationPlatform.Api.Endpoints.Users;
using EducationPlatform.Api.Endpoints.Users.DTO;
using EducationPlatform.Application.Identity.UseCases.Queries.GetUser;
using EducationPlatform.Application.Identity.UseCases.Queries.ListUsers;
using EducationPlatform.UnitTests.Api.Endpoints.Profiles;
using EducationPlatform.UnitTests.Application.Identity;
using MediatR;
using Moq;
using static EducationPlatform.UnitTests.Api.Endpoints.Materials.MaterialEndpointTestKit;

namespace EducationPlatform.UnitTests.Api.Endpoints.Users;

/// <summary>014 contracts/users-api.md: the Admin list and detail carry the display name, avatar and date.</summary>
public sealed class UserResponseFieldsTests
{
    private static readonly DateTimeOffset CreatedAt = new(2026, 11, 30, 20, 52, 28, TimeSpan.Zero);

    private readonly Mock<ISender> sender = new();
    private readonly Guid userId = Guid.NewGuid();

    [Fact]
    public async Task GetUser_HasDisplayNameAvatarAndCreatedAt()
    {
        sender.Setup(x => x.Send(It.IsAny<GetUserQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetUserResult.Success(Account()));
        var endpoint = TestAvatarUrls.Endpoint<GetUserEndpoint>(sender.Object);
        endpoint.HttpContext.Response.Body = new MemoryStream();

        await endpoint.HandleAsync(new UserIdRequest { Id = userId }, CancellationToken.None);

        AssertFields(await ReadJsonAsync(endpoint.HttpContext));
    }

    [Fact]
    public async Task ListUsers_RowsHaveDisplayNameAvatarAndCreatedAt()
    {
        sender.Setup(x => x.Send(It.IsAny<ListUsersQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ListUsersResult.Success([Account()], 1, 1, 20));
        var endpoint = TestAvatarUrls.Endpoint<ListUsersEndpoint>(sender.Object);
        endpoint.HttpContext.Response.Body = new MemoryStream();

        await endpoint.HandleAsync(new ListUsersRequest(), CancellationToken.None);

        AssertFields((await ReadJsonAsync(endpoint.HttpContext)).Prop("items")[0]);
    }

    private EducationPlatform.Application.Identity.DTO.UserAccount Account() =>
        IdentityTestData.Account(userId, roles: ["Student"]) with
        {
            DisplayName = "Ana Popescu",
            AvatarKey = "users/a/avatars/1.webp",
            CreatedAt = CreatedAt
        };

    private static void AssertFields(System.Text.Json.JsonElement user)
    {
        Assert.Equal("Ana Popescu", user.Prop("displayName").GetString());
        Assert.Equal("https://storage.test/users/a/avatars/1.webp", user.Prop("avatarUrl").GetString());
        Assert.Equal(CreatedAt, user.Prop("createdAt").GetDateTimeOffset());
    }
}

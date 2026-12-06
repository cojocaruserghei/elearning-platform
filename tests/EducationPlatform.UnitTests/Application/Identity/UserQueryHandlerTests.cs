using EducationPlatform.Application.Identity.DTO;
using EducationPlatform.Application.Identity.Interfaces;
using EducationPlatform.Application.Identity.UseCases.Queries.GetCurrentUser;
using EducationPlatform.Application.Identity.UseCases.Queries.GetUser;
using EducationPlatform.Application.Identity.UseCases.Queries.ListUsers;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Profiles.Services;
using Moq;

namespace EducationPlatform.UnitTests.Application.Identity;

public sealed class UserQueryHandlerTests
{
    private static readonly AvatarUrls NoAvatars =
        new(new Mock<IFileStorage>(MockBehavior.Strict).Object, new ProfileOptions());

    private readonly Mock<IIdentityService> identity = new(MockBehavior.Strict);

    [Fact]
    public async Task GetCurrentUser_Anonymous_ReturnsUnauthenticated()
    {
        var result = await new GetCurrentUserQueryHandler(
                IdentityTestData.CurrentUser(null).Object,
                identity.Object,
                NoAvatars)
            .Handle(new GetCurrentUserQuery(), CancellationToken.None);

        Assert.Equal(GetCurrentUserError.Unauthenticated, result.Error);
    }

    [Fact]
    public async Task GetCurrentUser_DeletedUser_ReturnsUserNotFound()
    {
        var userId = Guid.NewGuid();
        identity.Setup(x => x.FindByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserAccount?)null);

        var result = await new GetCurrentUserQueryHandler(
                IdentityTestData.CurrentUser(userId, "Student").Object,
                identity.Object,
                NoAvatars)
            .Handle(new GetCurrentUserQuery(), CancellationToken.None);

        Assert.Equal(GetCurrentUserError.UserNotFound, result.Error);
    }

    [Fact]
    public async Task GetCurrentUser_ReturnsTheCallersAccount()
    {
        var userId = Guid.NewGuid();
        var account = IdentityTestData.Account(userId, roles: ["Student"]);
        identity.Setup(x => x.FindByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        var result = await new GetCurrentUserQueryHandler(
                IdentityTestData.CurrentUser(userId, "Student").Object,
                identity.Object,
                NoAvatars)
            .Handle(new GetCurrentUserQuery(), CancellationToken.None);

        Assert.Same(account, result.User);
    }

    [Fact]
    public async Task GetUser_CallerIsNotAdmin_IsForbidden()
    {
        var result = await new GetUserQueryHandler(
                IdentityTestData.CurrentUser(Guid.NewGuid(), "Teacher").Object,
                identity.Object)
            .Handle(new GetUserQuery(Guid.NewGuid()), CancellationToken.None);

        Assert.Equal(GetUserError.Forbidden, result.Error);
    }

    [Fact]
    public async Task GetUser_UnknownUser_ReturnsUserNotFound()
    {
        identity.Setup(x => x.FindByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserAccount?)null);

        var result = await new GetUserQueryHandler(
                IdentityTestData.CurrentUser(Guid.NewGuid(), "Admin").Object,
                identity.Object)
            .Handle(new GetUserQuery(Guid.NewGuid()), CancellationToken.None);

        Assert.Equal(GetUserError.UserNotFound, result.Error);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("active", true)]
    [InlineData(" Inactive ", false)]
    public async Task ListUsers_PassesTheFilterAndReturnsThePage(string? status, bool? isActive)
    {
        var account = IdentityTestData.Account(roles: ["Teacher"]);
        identity.Setup(x => x.ListAsync(
                new UserListFilter("ana", "Teacher", isActive, 2, 5),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserListPage([account], 6));

        var result = await new ListUsersQueryHandler(
                IdentityTestData.CurrentUser(Guid.NewGuid(), "Admin").Object,
                identity.Object)
            .Handle(new ListUsersQuery(" ana ", " Teacher ", status, 2, 5), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal([account], result.Items);
        Assert.Equal(6, result.TotalCount);
        Assert.Equal(2, result.TotalPages);
    }

    [Fact]
    public async Task ListUsers_CallerIsNotAdmin_IsForbidden()
    {
        var result = await new ListUsersQueryHandler(
                IdentityTestData.CurrentUser(Guid.NewGuid(), "Student").Object,
                identity.Object)
            .Handle(new ListUsersQuery(null, null, null, 1, 20), CancellationToken.None);

        Assert.Equal(ListUsersError.Forbidden, result.Error);
    }
}

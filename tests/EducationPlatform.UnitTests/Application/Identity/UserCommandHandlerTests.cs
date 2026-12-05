using EducationPlatform.Application.Identity.DTO;
using EducationPlatform.Application.Identity.Interfaces;
using EducationPlatform.Application.Identity.UseCases.Commands.UnlockUser;
using EducationPlatform.Application.Identity.UseCases.Commands.UpdateUserRoles;
using EducationPlatform.Application.Identity.UseCases.Commands.UpdateUserStatus;
using Moq;

namespace EducationPlatform.UnitTests.Application.Identity;

public sealed class UserCommandHandlerTests
{
    private static readonly Guid AdminId = Guid.NewGuid();
    private static readonly Guid UserId = Guid.NewGuid();

    private readonly Mock<IIdentityService> identity = new(MockBehavior.Strict);

    private UpdateUserRolesCommandHandler RolesHandler(params string[] callerRoles) =>
        new(IdentityTestData.CurrentUser(AdminId, callerRoles).Object, identity.Object);

    private UpdateUserStatusCommandHandler StatusHandler(params string[] callerRoles) =>
        new(IdentityTestData.CurrentUser(AdminId, callerRoles).Object, identity.Object);

    [Fact]
    public async Task UpdateRoles_CallerIsNotAdmin_IsForbidden()
    {
        var result = await RolesHandler("Teacher")
            .Handle(new UpdateUserRolesCommand(UserId, ["Student"]), CancellationToken.None);

        Assert.Equal(UpdateUserRolesError.Forbidden, result.Error);
        identity.VerifyNoOtherCalls();
    }

    // 005 FR-008.
    [Fact]
    public async Task UpdateRoles_OwnRoles_IsRefused()
    {
        var result = await RolesHandler("Admin")
            .Handle(new UpdateUserRolesCommand(AdminId, ["Admin", "Teacher"]), CancellationToken.None);

        Assert.Equal(UpdateUserRolesError.CannotChangeOwnRoles, result.Error);
        identity.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(RoleChangeOutcome.UserNotFound, UpdateUserRolesError.UserNotFound)]
    [InlineData(RoleChangeOutcome.UnknownRole, UpdateUserRolesError.UnknownRole)]
    [InlineData(RoleChangeOutcome.LastActiveAdmin, UpdateUserRolesError.LastActiveAdmin)]
    [InlineData(RoleChangeOutcome.ConcurrentChange, UpdateUserRolesError.ConcurrentChange)]
    public async Task UpdateRoles_StoreRefuses_ReturnsTheMatchingError(
        RoleChangeOutcome outcome,
        UpdateUserRolesError expected)
    {
        identity.Setup(x => x.SetRolesAsync(UserId, It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(outcome);

        var result = await RolesHandler("Admin")
            .Handle(new UpdateUserRolesCommand(UserId, ["Student"]), CancellationToken.None);

        Assert.Equal(expected, result.Error);
    }

    [Fact]
    public async Task UpdateRoles_Updated_ReturnsTheStoredAccountWithTrimmedRolesSent()
    {
        var account = IdentityTestData.Account(UserId, roles: ["Teacher"]);
        identity.Setup(x => x.SetRolesAsync(
                UserId,
                It.Is<IReadOnlyCollection<string>>(roles => roles.SequenceEqual(new[] { "teacher" })),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(RoleChangeOutcome.Updated);
        identity.Setup(x => x.FindByIdAsync(UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        var result = await RolesHandler("Admin")
            .Handle(new UpdateUserRolesCommand(UserId, [" teacher "]), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Same(account, result.User);
    }

    // 005 FR-008: an admin can't deactivate themselves, but activating is a harmless no-op.
    [Fact]
    public async Task UpdateStatus_DeactivatingSelf_IsRefused()
    {
        var result = await StatusHandler("Admin")
            .Handle(new UpdateUserStatusCommand(AdminId, false), CancellationToken.None);

        Assert.Equal(UpdateUserStatusError.CannotDeactivateSelf, result.Error);
        identity.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UpdateStatus_ActivatingSelf_IsAllowed()
    {
        identity.Setup(x => x.SetActiveAsync(AdminId, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(StatusChangeOutcome.Updated);
        identity.Setup(x => x.FindByIdAsync(AdminId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(IdentityTestData.Account(AdminId, roles: ["Admin"]));

        var result = await StatusHandler("Admin")
            .Handle(new UpdateUserStatusCommand(AdminId, true), CancellationToken.None);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task UpdateStatus_CallerIsNotAdmin_IsForbidden()
    {
        var result = await StatusHandler("Student")
            .Handle(new UpdateUserStatusCommand(UserId, false), CancellationToken.None);

        Assert.Equal(UpdateUserStatusError.Forbidden, result.Error);
    }

    [Theory]
    [InlineData(StatusChangeOutcome.UserNotFound, UpdateUserStatusError.UserNotFound)]
    [InlineData(StatusChangeOutcome.LastActiveAdmin, UpdateUserStatusError.LastActiveAdmin)]
    [InlineData(StatusChangeOutcome.ConcurrentChange, UpdateUserStatusError.ConcurrentChange)]
    public async Task UpdateStatus_StoreRefuses_ReturnsTheMatchingError(
        StatusChangeOutcome outcome,
        UpdateUserStatusError expected)
    {
        identity.Setup(x => x.SetActiveAsync(UserId, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(outcome);

        var result = await StatusHandler("Admin")
            .Handle(new UpdateUserStatusCommand(UserId, false), CancellationToken.None);

        Assert.Equal(expected, result.Error);
    }

    [Fact]
    public async Task Unlock_KnownUser_Succeeds()
    {
        identity.Setup(x => x.UnlockAsync(UserId, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await new UnlockUserCommandHandler(
                IdentityTestData.CurrentUser(AdminId, "Admin").Object,
                identity.Object)
            .Handle(new UnlockUserCommand(UserId), CancellationToken.None);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task Unlock_UnknownUser_ReturnsUserNotFound()
    {
        identity.Setup(x => x.UnlockAsync(UserId, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var result = await new UnlockUserCommandHandler(
                IdentityTestData.CurrentUser(AdminId, "Admin").Object,
                identity.Object)
            .Handle(new UnlockUserCommand(UserId), CancellationToken.None);

        Assert.Equal(UnlockUserError.UserNotFound, result.Error);
    }

    [Fact]
    public async Task Unlock_CallerIsNotAdmin_IsForbidden()
    {
        var result = await new UnlockUserCommandHandler(
                IdentityTestData.CurrentUser(AdminId, "Teacher").Object,
                identity.Object)
            .Handle(new UnlockUserCommand(UserId), CancellationToken.None);

        Assert.Equal(UnlockUserError.Forbidden, result.Error);
    }
}

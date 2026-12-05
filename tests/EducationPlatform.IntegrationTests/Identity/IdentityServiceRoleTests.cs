using EducationPlatform.Application.Identity.DTO;

namespace EducationPlatform.IntegrationTests.Identity;

[Collection(PostgresCollection.Name)]
public sealed class IdentityServiceRoleTests(PostgresFixture fixture)
{
    // 005 T030 (Gap 1): an inactive admin can't administer the system, so it must not count.
    [Fact]
    public async Task SetRoles_RemovingAdminFromTheOnlyActiveAdmin_IsRefusedEvenWithAnInactiveAdmin()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        var activeAdmin = await host.CreateUserAsync("active-admin@example.com", "Admin");
        await host.CreateUserAsync("inactive-admin@example.com", "Admin", isActive: false);

        var outcome = await host.IdentityAsync(identity =>
            identity.SetRolesAsync(activeAdmin, ["Teacher"]));

        Assert.Equal(RoleChangeOutcome.LastActiveAdmin, outcome);
        Assert.Equal(["Admin"], await host.GetRolesAsync(activeAdmin));
    }

    [Fact]
    public async Task SetRoles_RemovingAdminWhileAnotherActiveAdminExists_ReplacesRolesAndUpdatesStamp()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        var admin = await host.CreateUserAsync("admin@example.com", "Admin");
        await host.CreateUserAsync("other-admin@example.com", "Admin");
        var stampBefore = (await host.GetUserAsync(admin)).SecurityStamp;

        var outcome = await host.IdentityAsync(identity =>
            identity.SetRolesAsync(admin, ["Teacher", "Student"]));

        Assert.Equal(RoleChangeOutcome.Updated, outcome);
        Assert.Equal(["Student", "Teacher"], (await host.GetRolesAsync(admin)).Order());
        Assert.NotEqual(stampBefore, (await host.GetUserAsync(admin)).SecurityStamp);
    }

    [Fact]
    public async Task SetRoles_UsesTheStoredRoleNames()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        var user = await host.CreateUserAsync("user@example.com", "Student");

        await host.IdentityAsync(identity => identity.SetRolesAsync(user, ["teacher"]));

        var account = await host.IdentityAsync(identity => identity.FindByIdAsync(user));
        Assert.Equal(["Teacher"], account!.Roles);
    }

    [Fact]
    public async Task SetRoles_SameRoles_KeepsTheSecurityStamp()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        var user = await host.CreateUserAsync("user@example.com", "Student");
        var stampBefore = (await host.GetUserAsync(user)).SecurityStamp;

        var outcome = await host.IdentityAsync(identity => identity.SetRolesAsync(user, ["Student"]));

        Assert.Equal(RoleChangeOutcome.Updated, outcome);
        Assert.Equal(stampBefore, (await host.GetUserAsync(user)).SecurityStamp);
    }

    [Fact]
    public async Task SetRoles_UnknownRole_ChangesNothing()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        var user = await host.CreateUserAsync("user@example.com", "Student");

        var outcome = await host.IdentityAsync(identity =>
            identity.SetRolesAsync(user, ["Teacher", "Owner"]));

        Assert.Equal(RoleChangeOutcome.UnknownRole, outcome);
        Assert.Equal(["Student"], await host.GetRolesAsync(user));
    }

    [Fact]
    public async Task SetRoles_UnknownUser_ReturnsUserNotFound()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);

        var outcome = await host.IdentityAsync(identity =>
            identity.SetRolesAsync(Guid.NewGuid(), ["Student"]));

        Assert.Equal(RoleChangeOutcome.UserNotFound, outcome);
    }
}

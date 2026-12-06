using EducationPlatform.Application.Identity.DTO;

namespace EducationPlatform.IntegrationTests.Identity;

[Collection(PostgresCollection.Name)]
public sealed class IdentityServiceAccountTests(PostgresFixture fixture)
{
    [Fact]
    public async Task CreateStudent_CreatesAnActiveStudentWithTheDisplayName()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);

        var userId = await host.IdentityAsync(identity => identity.CreateStudentAsync(
            "new@example.com",
            IdentityTestHost.Password,
            "New Student",
            null));

        Assert.NotNull(userId);
        var account = await host.IdentityAsync(identity => identity.FindByIdAsync(userId.Value));
        Assert.NotNull(account);
        Assert.Equal("new@example.com", account.Email);
        Assert.Equal("New Student", account.DisplayName);
        Assert.True(account.IsActive);
        Assert.Equal(["Student"], account.Roles);
    }

    [Fact]
    public async Task CreateStudent_EmailAlreadyRegisteredInAnyCase_ReturnsNull()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        await host.CreateUserAsync("taken@example.com", "Student");

        var userId = await host.IdentityAsync(identity => identity.CreateStudentAsync(
            "TAKEN@example.com",
            IdentityTestHost.Password,
            "Someone",
            null));

        Assert.Null(userId);
    }

    [Fact]
    public async Task CheckPassword_RightPassword_ReturnsTheUser()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        var user = await host.CreateUserAsync("user@example.com", "Student");

        var result = await host.IdentityAsync(identity =>
            identity.CheckPasswordAsync("user@example.com", IdentityTestHost.Password));

        Assert.Equal(user, result);
    }

    [Fact]
    public async Task CheckPassword_WrongPassword_FailsAndCountsTowardLockout()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        var user = await host.CreateUserAsync("user@example.com", "Student");

        var result = await host.IdentityAsync(identity =>
            identity.CheckPasswordAsync("user@example.com", "Wrong-Password-1234"));

        Assert.Null(result);
        Assert.Equal(1, (await host.GetUserAsync(user)).AccessFailedCount);
    }

    [Fact]
    public async Task CheckPassword_UnknownEmail_Fails()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);

        var result = await host.IdentityAsync(identity =>
            identity.CheckPasswordAsync("nobody@example.com", IdentityTestHost.Password));

        Assert.Null(result);
    }

    [Fact]
    public async Task CheckPassword_InactiveUserWithRightPassword_Fails()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        await host.CreateUserAsync("inactive@example.com", "Student", isActive: false);

        var result = await host.IdentityAsync(identity =>
            identity.CheckPasswordAsync("inactive@example.com", IdentityTestHost.Password));

        Assert.Null(result);
    }

    // 005 FR-003: five failures lock the account; then even the right password fails until an
    // admin unlocks it (Gap 10) or 15 minutes pass.
    [Fact]
    public async Task CheckPassword_AfterFiveFailures_IsLockedOutUntilUnlocked()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        var user = await host.CreateUserAsync("user@example.com", "Student");

        for (var attempt = 0; attempt < 5; attempt++)
        {
            await host.IdentityAsync(identity =>
                identity.CheckPasswordAsync("user@example.com", "Wrong-Password-1234"));
        }

        var lockedUser = await host.GetUserAsync(user);
        Assert.True(lockedUser.LockoutEnd > DateTimeOffset.UtcNow.AddMinutes(14));
        Assert.Null(await host.IdentityAsync(identity =>
            identity.CheckPasswordAsync("user@example.com", IdentityTestHost.Password)));

        Assert.True(await host.IdentityAsync(identity => identity.UnlockAsync(user)));

        Assert.Equal(user, await host.IdentityAsync(identity =>
            identity.CheckPasswordAsync("user@example.com", IdentityTestHost.Password)));
        Assert.Equal(0, (await host.GetUserAsync(user)).AccessFailedCount);
    }

    [Fact]
    public async Task Unlock_UnknownUser_ReturnsFalse()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);

        Assert.False(await host.IdentityAsync(identity => identity.UnlockAsync(Guid.NewGuid())));
    }

    [Fact]
    public async Task List_FiltersBySearchRoleAndStatus_AndIncludesDisplayNamesAndRoles()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        var ana = await host.CreateUserAsync("ana@example.com", "Teacher", displayName: "Ana Popescu");
        await host.CreateUserAsync("bob@example.com", "Student", displayName: "Bob Ionescu");
        await host.CreateUserAsync("carol@school.org", "Teacher", isActive: false, displayName: "Carol");

        var byEmail = await host.IdentityAsync(identity =>
            identity.ListAsync(new UserListFilter("EXAMPLE.com", null, null, 1, 10)));
        Assert.Equal(2, byEmail.TotalCount);

        var byName = await host.IdentityAsync(identity =>
            identity.ListAsync(new UserListFilter("popescu", null, null, 1, 10)));
        var item = Assert.Single(byName.Items);
        Assert.Equal(ana, item.Id);
        Assert.Equal("Ana Popescu", item.DisplayName);
        Assert.Equal(["Teacher"], item.Roles);

        var activeTeachers = await host.IdentityAsync(identity =>
            identity.ListAsync(new UserListFilter(null, "teacher", true, 1, 10)));
        Assert.Equal(ana, Assert.Single(activeTeachers.Items).Id);

        var inactive = await host.IdentityAsync(identity =>
            identity.ListAsync(new UserListFilter(null, null, false, 1, 10)));
        Assert.Equal("carol@school.org", Assert.Single(inactive.Items).Email);
    }

    [Fact]
    public async Task List_PagesInEmailOrder()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        await host.CreateUserAsync("c@example.com");
        await host.CreateUserAsync("a@example.com");
        await host.CreateUserAsync("b@example.com");

        var page = await host.IdentityAsync(identity =>
            identity.ListAsync(new UserListFilter(null, null, null, 2, 2)));

        Assert.Equal(3, page.TotalCount);
        Assert.Equal("c@example.com", Assert.Single(page.Items).Email);
        Assert.Empty(Assert.Single(page.Items).Roles);
    }
}

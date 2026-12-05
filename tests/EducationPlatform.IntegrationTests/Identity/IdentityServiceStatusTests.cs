using EducationPlatform.Application.Identity.DTO;

namespace EducationPlatform.IntegrationTests.Identity;

[Collection(PostgresCollection.Name)]
public sealed class IdentityServiceStatusTests(PostgresFixture fixture)
{
    [Fact]
    public async Task SetActive_DeactivatingTheLastActiveAdmin_IsRefused()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        var admin = await host.CreateUserAsync("admin@example.com", "Admin");
        await host.CreateUserAsync("inactive-admin@example.com", "Admin", isActive: false);

        var outcome = await host.IdentityAsync(identity => identity.SetActiveAsync(admin, false));

        Assert.Equal(StatusChangeOutcome.LastActiveAdmin, outcome);
        Assert.True((await host.GetUserAsync(admin)).IsActive);
    }

    [Fact]
    public async Task SetActive_DeactivatingAnAdminWithAnotherActiveAdmin_DeactivatesAndUpdatesStamp()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        var admin = await host.CreateUserAsync("admin@example.com", "Admin");
        await host.CreateUserAsync("other-admin@example.com", "Admin");
        var stampBefore = (await host.GetUserAsync(admin)).SecurityStamp;

        var outcome = await host.IdentityAsync(identity => identity.SetActiveAsync(admin, false));

        Assert.Equal(StatusChangeOutcome.Updated, outcome);
        var user = await host.GetUserAsync(admin);
        Assert.False(user.IsActive);
        Assert.NotEqual(stampBefore, user.SecurityStamp);
    }

    [Fact]
    public async Task SetActive_SameStatus_KeepsTheSecurityStamp()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        var user = await host.CreateUserAsync("user@example.com", "Student");
        var stampBefore = (await host.GetUserAsync(user)).SecurityStamp;

        var outcome = await host.IdentityAsync(identity => identity.SetActiveAsync(user, true));

        Assert.Equal(StatusChangeOutcome.Updated, outcome);
        Assert.Equal(stampBefore, (await host.GetUserAsync(user)).SecurityStamp);
    }

    [Fact]
    public async Task SetActive_ReactivatingAUser_UpdatesStamp()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        var user = await host.CreateUserAsync("user@example.com", "Student", isActive: false);
        var stampBefore = (await host.GetUserAsync(user)).SecurityStamp;

        var outcome = await host.IdentityAsync(identity => identity.SetActiveAsync(user, true));

        Assert.Equal(StatusChangeOutcome.Updated, outcome);
        Assert.True((await host.GetUserAsync(user)).IsActive);
        Assert.NotEqual(stampBefore, (await host.GetUserAsync(user)).SecurityStamp);
    }

    [Fact]
    public async Task SetActive_UnknownUser_ReturnsUserNotFound()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);

        var outcome = await host.IdentityAsync(identity => identity.SetActiveAsync(Guid.NewGuid(), false));

        Assert.Equal(StatusChangeOutcome.UserNotFound, outcome);
    }
}

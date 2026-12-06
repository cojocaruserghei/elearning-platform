using EducationPlatform.Application.Identity.DTO;

namespace EducationPlatform.IntegrationTests.Identity;

/// <summary>014 US1 AC5, research R7.</summary>
[Collection(PostgresCollection.Name)]
public sealed class ChangePasswordTests(PostgresFixture fixture)
{
    private const string NewPassword = "Brand-New-Pass-5678";

    [Fact]
    public async Task Change_UpdatesTheHashAndTheSecurityStamp()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        var userId = await host.CreateUserAsync("ana@example.com", "Student");
        var before = await host.GetUserAsync(userId);

        var outcome = await host.IdentityAsync(identity =>
            identity.ChangePasswordAsync(userId, IdentityTestHost.Password, NewPassword));

        Assert.Equal(PasswordChangeStatus.Changed, outcome.Status);
        var after = await host.GetUserAsync(userId);
        Assert.NotEqual(before.PasswordHash, after.PasswordHash);
        Assert.NotEqual(before.SecurityStamp, after.SecurityStamp);
        Assert.Equal(userId, await host.IdentityAsync(identity => identity.CheckPasswordAsync("ana@example.com", NewPassword)));
        Assert.Null(await host.IdentityAsync(identity => identity.CheckPasswordAsync("ana@example.com", IdentityTestHost.Password)));
    }

    [Fact]
    public async Task APasswordWithoutASymbol_IsAccepted()
    {
        // 005 FR-002 asks for a digit, an uppercase and a lowercase letter only; the validators check
        // the same rules, so Identity must not add its default symbol rule.
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        var userId = await host.CreateUserAsync("ana@example.com", "Student");

        var outcome = await host.IdentityAsync(identity =>
            identity.ChangePasswordAsync(userId, IdentityTestHost.Password, "NoSymbolsHere1234"));

        Assert.Equal(PasswordChangeStatus.Changed, outcome.Status);
    }

    [Fact]
    public async Task WrongCurrentPassword_ChangesNothing_AndDoesNotCountTowardLockout()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        var userId = await host.CreateUserAsync("ana@example.com", "Student");
        var before = await host.GetUserAsync(userId);

        for (var attempt = 0; attempt < 6; attempt++)
        {
            var outcome = await host.IdentityAsync(identity =>
                identity.ChangePasswordAsync(userId, "Not-The-Password-1", NewPassword));
            Assert.Equal(PasswordChangeStatus.WrongPassword, outcome.Status);
        }

        var after = await host.GetUserAsync(userId);
        Assert.Equal(before.PasswordHash, after.PasswordHash);
        Assert.Equal(before.SecurityStamp, after.SecurityStamp);
        Assert.Equal(0, after.AccessFailedCount);
        Assert.Null(after.LockoutEnd);
    }

    [Fact]
    public async Task MissingOrInactiveUser_IsNotFound()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        var inactive = await host.CreateUserAsync("old@example.com", "Student", isActive: false);

        Assert.Equal(
            PasswordChangeStatus.NotFound,
            (await host.IdentityAsync(identity => identity.ChangePasswordAsync(Guid.NewGuid(), "a", NewPassword))).Status);
        Assert.Equal(
            PasswordChangeStatus.NotFound,
            (await host.IdentityAsync(identity => identity.ChangePasswordAsync(inactive, IdentityTestHost.Password, NewPassword))).Status);
    }

    [Fact]
    public async Task RevokeAll_EndsEveryOldRefreshToken_AndANewOneWorks()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        var userId = await host.CreateUserAsync("ana@example.com", "Student");
        var other = await host.CreateUserAsync("other@example.com", "Student");
        var first = await host.TokensAsync(tokens => tokens.IssueAsync(userId));
        var second = await host.TokensAsync(tokens => tokens.IssueAsync(userId));
        var othersToken = await host.TokensAsync(tokens => tokens.IssueAsync(other));

        await host.IdentityAsync(identity => identity.ChangePasswordAsync(userId, IdentityTestHost.Password, NewPassword));
        await host.TokensAsync(async tokens =>
        {
            await tokens.RevokeAllAsync(userId);
            return 0;
        });
        var fresh = await host.TokensAsync(tokens => tokens.IssueAsync(userId));

        Assert.Null(await host.TokensAsync(tokens => tokens.RedeemAsync(first.RefreshToken)));
        Assert.Null(await host.TokensAsync(tokens => tokens.RedeemAsync(second.RefreshToken)));
        Assert.Equal(userId, await host.TokensAsync(tokens => tokens.RedeemAsync(fresh.RefreshToken)));
        Assert.Equal(other, await host.TokensAsync(tokens => tokens.RedeemAsync(othersToken.RefreshToken)));
    }
}

using System.Security.Claims;
using EducationPlatform.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EducationPlatform.IntegrationTests.Identity;

[Collection(PostgresCollection.Name)]
public sealed class AuthTokenServiceTests(PostgresFixture fixture)
{
    // 005 FR-004: the access token is one the bearer scheme accepts, for 15 minutes.
    [Fact]
    public async Task Issue_ReturnsABearerAccessTokenWithTheUsersClaims()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        var user = await host.CreateUserAsync("teacher@example.com", "Teacher");

        var tokens = await host.TokensAsync(service => service.IssueAsync(user));

        var options = host.Services
            .GetRequiredService<IOptionsMonitor<BearerTokenOptions>>()
            .Get(IdentityConstants.BearerScheme);
        var ticket = options.BearerTokenProtector.Unprotect(tokens.AccessToken);

        Assert.NotNull(ticket);
        Assert.Equal(user.ToString(), ticket.Principal.FindFirstValue(ClaimTypes.NameIdentifier));
        Assert.True(ticket.Principal.IsInRole("Teacher"));
        // The ticket keeps whole seconds.
        Assert.NotNull(ticket.Properties.ExpiresUtc);
        Assert.Equal(
            host.Clock.Now + TimeSpan.FromMinutes(15),
            ticket.Properties.ExpiresUtc.Value,
            TimeSpan.FromSeconds(1));
        Assert.Equal(TimeSpan.FromMinutes(15), tokens.AccessTokenLifetime);
        Assert.Equal(host.Clock.Now + TimeSpan.FromDays(7), tokens.RefreshTokenExpiresAt);
    }

    // 005 FR-006a: rotation. A refresh token works once.
    [Fact]
    public async Task Redeem_WorksOnlyOnce()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        var user = await host.CreateUserAsync("user@example.com", "Student");
        var tokens = await host.TokensAsync(service => service.IssueAsync(user));

        Assert.Equal(user, await host.TokensAsync(service => service.RedeemAsync(tokens.RefreshToken)));
        Assert.Null(await host.TokensAsync(service => service.RedeemAsync(tokens.RefreshToken)));
    }

    [Fact]
    public async Task Redeem_TwoRequestsAtOnce_OnlyOneSucceeds()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        var user = await host.CreateUserAsync("user@example.com", "Student");
        var tokens = await host.TokensAsync(service => service.IssueAsync(user));

        var results = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ =>
            host.TokensAsync(service => service.RedeemAsync(tokens.RefreshToken))));

        Assert.Single(results, result => result == user);
    }

    [Fact]
    public async Task Redeem_ExpiredToken_Fails()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        var user = await host.CreateUserAsync("user@example.com", "Student");
        var tokens = await host.TokensAsync(service => service.IssueAsync(user));

        host.Clock.Advance(TimeSpan.FromDays(7));

        Assert.Null(await host.TokensAsync(service => service.RedeemAsync(tokens.RefreshToken)));
    }

    // 005 FR-005, FR-006: a role or status change updates the stamp, which ends the token.
    [Fact]
    public async Task Redeem_AfterTheSecurityStampChanged_Fails()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        var user = await host.CreateUserAsync("user@example.com", "Student");
        var tokens = await host.TokensAsync(service => service.IssueAsync(user));

        await host.IdentityAsync(identity => identity.SetRolesAsync(user, ["Teacher"]));

        Assert.Null(await host.TokensAsync(service => service.RedeemAsync(tokens.RefreshToken)));
    }

    // 005 FR-006a: logout.
    [Fact]
    public async Task Redeem_AfterRevoke_Fails()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        var user = await host.CreateUserAsync("user@example.com", "Student");
        var tokens = await host.TokensAsync(service => service.IssueAsync(user));

        await host.InScopeAsync(provider => provider
            .GetRequiredService<EducationPlatform.Application.Identity.Interfaces.IAuthTokenService>()
            .RevokeAsync(tokens.RefreshToken));

        Assert.Null(await host.TokensAsync(service => service.RedeemAsync(tokens.RefreshToken)));
    }

    [Fact]
    public async Task Redeem_UnknownToken_Fails()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);

        Assert.Null(await host.TokensAsync(service => service.RedeemAsync("not-a-token")));
    }

    [Fact]
    public async Task Issue_StoresOnlyAHashAndDropsTheUsersExpiredTokens()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        var user = await host.CreateUserAsync("user@example.com", "Student");
        var first = await host.TokensAsync(service => service.IssueAsync(user));

        host.Clock.Advance(TimeSpan.FromDays(8));
        var second = await host.TokensAsync(service => service.IssueAsync(user));

        await using var context = PostgresFixture.CreateDbContext(host.ConnectionString);
        var stored = Assert.Single(context.Set<RefreshToken>());
        Assert.NotEqual(second.RefreshToken, stored.TokenHash);
        Assert.NotEqual(first.RefreshToken, second.RefreshToken);
        Assert.Equal(64, stored.TokenHash.Length);
    }
}

using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using EducationPlatform.Application.Identity.DTO;
using EducationPlatform.Application.Identity.Interfaces;
using EducationPlatform.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EducationPlatform.Infrastructure.Identity;

/// <summary>
/// Access tokens are the bearer scheme's own data-protection tokens, so the bearer handler still
/// validates them. Refresh tokens are random values whose hashes are stored in <c>RefreshTokens</c>,
/// so logout and rotation can revoke them (005 FR-006a).
/// </summary>
public sealed class AuthTokenService(
    UserManager<ApplicationUser> userManager,
    IUserClaimsPrincipalFactory<ApplicationUser> principalFactory,
    IOptionsMonitor<BearerTokenOptions> bearerTokenOptions,
    EducationPlatformDbContext dbContext,
    TimeProvider timeProvider)
    : IAuthTokenService
{
    private const int RefreshTokenBytes = 32;

    public async Task<AuthTokens> IssueAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString())
                   ?? throw new InvalidOperationException($"User '{userId}' does not exist.");

        var options = bearerTokenOptions.Get(IdentityConstants.BearerScheme);
        var now = timeProvider.GetUtcNow();

        var principal = await principalFactory.CreateAsync(user);

        var accessTicket = new AuthenticationTicket(
            principal,
            new AuthenticationProperties { ExpiresUtc = now + options.BearerTokenExpiration },
            $"{IdentityConstants.BearerScheme}:AccessToken");

        var accessToken = options.BearerTokenProtector.Protect(accessTicket);

        var refreshToken = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(RefreshTokenBytes));
        var refreshTokenExpiresAt = now + options.RefreshTokenExpiration;

        // Expired tokens are of no use; drop the user's old ones while we are here.
        await dbContext.RefreshTokens
            .Where(token => token.UserId == user.Id && token.ExpiresAt <= now)
            .ExecuteDeleteAsync(cancellationToken);

        dbContext.RefreshTokens.Add(RefreshToken.Create(
            user.Id,
            Hash(refreshToken),
            user.SecurityStamp ?? string.Empty,
            now,
            refreshTokenExpiresAt));

        await dbContext.SaveChangesAsync(cancellationToken);

        return new AuthTokens(
            accessToken,
            options.BearerTokenExpiration,
            refreshToken,
            refreshTokenExpiresAt);
    }

    public async Task<Guid?> RedeemAsync(
        string refreshToken,
        CancellationToken cancellationToken = default)
    {
        var tokenHash = Hash(refreshToken);
        var now = timeProvider.GetUtcNow();

        // One statement, so two requests with the same token can't both redeem it.
        var revoked = await dbContext.RefreshTokens
            .Where(token =>
                token.TokenHash == tokenHash &&
                token.RevokedAt == null &&
                token.ExpiresAt > now)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(token => token.RevokedAt, now),
                cancellationToken);

        if (revoked == 0)
        {
            return null;
        }

        var issued = await dbContext.RefreshTokens
            .AsNoTracking()
            .Where(token => token.TokenHash == tokenHash)
            .Select(token => new { token.UserId, token.SecurityStamp })
            .SingleAsync(cancellationToken);

        var user = await userManager.FindByIdAsync(issued.UserId.ToString());

        // Roles or status changed after the token was issued (FR-005, FR-006).
        if (user is null || user.SecurityStamp != issued.SecurityStamp)
        {
            return null;
        }

        return user.Id;
    }

    public Task RevokeAsync(
        string refreshToken,
        CancellationToken cancellationToken = default)
    {
        var tokenHash = Hash(refreshToken);
        var now = timeProvider.GetUtcNow();

        return dbContext.RefreshTokens
            .Where(token => token.TokenHash == tokenHash && token.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(token => token.RevokedAt, now),
                cancellationToken);
    }

    public Task RevokeAllAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();

        return dbContext.RefreshTokens
            .Where(token => token.UserId == userId && token.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(token => token.RevokedAt, now),
                cancellationToken);
    }

    private static string Hash(string refreshToken) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));
}

using EducationPlatform.Application.Identity.DTO;

namespace EducationPlatform.Application.Identity.Interfaces;

/// <summary>
/// Issues access tokens (15 minutes) and refresh tokens (7 days), and keeps the refresh tokens on the
/// server so they can be revoked (005 FR-004, FR-006a).
/// </summary>
public interface IAuthTokenService
{
    Task<AuthTokens> IssueAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Revokes the refresh token and returns its user's ID. Returns <c>null</c> when the token is
    /// unknown, expired, already revoked, or was issued before the user's security stamp changed
    /// (FR-005). A token can be redeemed only once, even by two requests at the same time.
    /// </summary>
    Task<Guid?> RedeemAsync(
        string refreshToken,
        CancellationToken cancellationToken = default);

    /// <summary>Revokes the refresh token if it is still valid (logout). Unknown tokens are ignored.</summary>
    Task RevokeAsync(
        string refreshToken,
        CancellationToken cancellationToken = default);

    /// <summary>Revokes every valid refresh token of the user (014 research R7).</summary>
    Task RevokeAllAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}

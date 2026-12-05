namespace EducationPlatform.Application.Identity.DTO;

/// <summary>
/// The result of login, register and refresh (005 FR-004). The API returns the access token in the
/// body and the refresh token only in an HttpOnly cookie (FR-006b).
/// </summary>
public sealed record AuthTokens(
    string AccessToken,
    TimeSpan AccessTokenLifetime,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt);

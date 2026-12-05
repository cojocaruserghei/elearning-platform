namespace EducationPlatform.Api.Endpoints.Identity.DTO;

/// <summary>
/// The body of a successful login, register or refresh (005 FR-004). The refresh token is not in
/// the body: it travels only in the HttpOnly refresh cookie (FR-006b).
/// </summary>
/// <param name="TokenType">Always <c>Bearer</c>.</param>
/// <param name="ExpiresIn">Seconds until the access token expires.</param>
public sealed record TokenResponse(
    string TokenType,
    string AccessToken,
    int ExpiresIn);

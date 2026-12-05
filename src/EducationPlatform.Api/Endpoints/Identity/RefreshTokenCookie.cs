using EducationPlatform.Api.Endpoints.Identity.DTO;
using EducationPlatform.Application.Identity.DTO;

namespace EducationPlatform.Api.Endpoints.Identity;

/// <summary>
/// The refresh token cookie (005 FR-006b): HttpOnly so scripts can't read it, Secure, SameSite=Strict
/// so other sites can't make the browser send it, and sent only to <c>/api/identity</c>.
/// </summary>
internal static class RefreshTokenCookie
{
    public const string Name = "ep_refresh_token";
    public const string Path = "/api/identity";

    public static string? Read(HttpRequest request) =>
        request.Cookies.TryGetValue(Name, out var value) ? value : null;

    /// <summary>Sets the cookie and returns the response body for the new tokens.</summary>
    public static TokenResponse Issue(HttpResponse response, AuthTokens tokens)
    {
        response.Cookies.Append(Name, tokens.RefreshToken, Options(tokens.RefreshTokenExpiresAt));

        return new TokenResponse(
            "Bearer",
            tokens.AccessToken,
            (int)tokens.AccessTokenLifetime.TotalSeconds);
    }

    public static void Clear(HttpResponse response) =>
        response.Cookies.Delete(Name, Options(expires: null));

    private static CookieOptions Options(DateTimeOffset? expires) =>
        new()
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = Path,
            Expires = expires,
            IsEssential = true
        };
}

namespace EducationPlatform.Api.Endpoints.Identity.DTO;

/// <summary>
/// 023 contracts/google-sign-in-api.md, from the query string. Every value is optional and checked by
/// <see cref="GoogleSignInRedirects"/>: <see cref="From"/> is <c>login</c> or <c>register</c>,
/// <see cref="ReturnTo"/> a local path, <see cref="Language"/> en, ro or ru.
/// </summary>
public sealed class GoogleSignInStartRequest
{
    public string? From { get; set; }

    public string? ReturnTo { get; set; }

    public string? Language { get; set; }
}

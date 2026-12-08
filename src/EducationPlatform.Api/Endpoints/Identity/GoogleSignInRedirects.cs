using System.Net.Http;
using EducationPlatform.Application.Profiles;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;

namespace EducationPlatform.Api.Endpoints.Identity;

/// <summary>
/// 023 research R3, R7: where the Google sign-in steps send the browser. Every target is a path on the
/// SPA's own origin, and none carries a token or anything from Google.
/// </summary>
public static class GoogleSignInRedirects
{
    public const string StartPath = "/api/identity/google/start";
    public const string CompletePath = "/api/identity/google/complete";
    public const string CompletePagePath = "/auth/google/complete";

    // Keys of the authentication properties carried through Google in the protected state.
    public const string FromKey = "ep.from";
    public const string ReturnToKey = "ep.returnTo";
    public const string LanguageKey = "ep.language";

    public const string Login = "login";
    public const string Register = "register";

    private const int MaxReturnToLength = 2048;

    /// <summary>The closed set of <c>?google=</c> failure codes (contracts/google-sign-in-api.md).</summary>
    public static class Codes
    {
        public const string Cancelled = "cancelled";
        public const string Unverified = "unverified";
        public const string Deactivated = "deactivated";
        public const string Conflict = "conflict";
        public const string Unavailable = "unavailable";
        public const string RateLimited = "rate-limited";
    }

    /// <summary>The page failures return to: <c>register</c>, else <c>login</c>.</summary>
    public static string From(string? value) =>
        string.Equals(value, Register, StringComparison.Ordinal) ? Register : Login;

    /// <summary>
    /// <paramref name="value"/> when it is a path inside this app, else <c>/</c>: it must start with one
    /// <c>/</c>, have no backslash or control character, and be at most 2048 characters.
    /// </summary>
    public static string SafeReturnTo(string? value)
    {
        if (string.IsNullOrEmpty(value) ||
            value.Length > MaxReturnToLength ||
            value[0] != '/' ||
            value.StartsWith("//", StringComparison.Ordinal) ||
            value.Contains('\\', StringComparison.Ordinal) ||
            value.Any(char.IsControl))
        {
            return "/";
        }

        return value;
    }

    /// <summary>en, ro or ru; anything else is dropped.</summary>
    public static string? Language(string? value) =>
        ProfileRules.IsLanguage(value) ? value : null;

    public static string Failure(string? from, string code) =>
        $"/{From(from)}?google={code}";

    public static string Complete(string? returnTo) =>
        $"{CompletePagePath}?returnTo={Uri.EscapeDataString(SafeReturnTo(returnTo))}";

    public static string? Item(AuthenticationProperties? properties, string key) =>
        properties is not null && properties.Items.TryGetValue(key, out var value) ? value : null;

    /// <summary>
    /// Research R7: a failure at Google's step (cancelled, refused, bad or replayed state, or Google
    /// unreachable) returns to the page the sign-in started from with a code, never an error page. Logs
    /// only the failure's type, because its message can echo query values (research R11).
    /// </summary>
    public static void ConfigureEvents(GoogleOptions options) =>
        options.Events.OnRemoteFailure = context =>
        {
            var code = IsUnreachable(context.Failure) ? Codes.Unavailable : Codes.Cancelled;

            context.HttpContext.RequestServices
                .GetRequiredService<ILoggerFactory>()
                .CreateLogger(typeof(GoogleSignInRedirects))
                .LogInformation(
                    "Google sign-in failed at the remote step ({FailureType}); answered {Code}.",
                    context.Failure?.GetType().Name,
                    code);

            context.Response.Redirect(Failure(Item(context.Properties, FromKey), code));
            context.HandleResponse();
            return Task.CompletedTask;
        };

    private static bool IsUnreachable(Exception? failure)
    {
        for (var current = failure; current is not null; current = current.InnerException)
        {
            if (current is HttpRequestException or TaskCanceledException)
            {
                return true;
            }
        }

        return false;
    }
}

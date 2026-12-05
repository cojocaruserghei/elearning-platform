using Microsoft.AspNetCore.Mvc;
using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace EducationPlatform.Api.Endpoints.Identity;

/// <summary>The ProblemDetails failures of the identity and user endpoints (005 Gap 5).</summary>
internal static class IdentityProblems
{
    private const string ProblemJson = "application/problem+json";

    // 005 Gap 7: one message for every login failure.
    public static Task SendInvalidCredentialsAsync(HttpContext httpContext, CancellationToken ct) =>
        SendAsync(
            httpContext,
            StatusCodes.Status401Unauthorized,
            "Invalid email or password.",
            "The email or password is wrong, or the account can't sign in right now.",
            ct);

    public static Task SendInvalidRefreshTokenAsync(HttpContext httpContext, CancellationToken ct) =>
        SendAsync(
            httpContext,
            StatusCodes.Status401Unauthorized,
            "Session expired.",
            "The refresh token is missing, expired or revoked. Log in again.",
            ct);

    // 005 FR-001. Registration logs the user in, so the email can't be kept secret here; the rate
    // limit (FR-003a) slows down anyone trying emails.
    public static async Task SendEmailAlreadyRegisteredAsync(HttpContext httpContext, CancellationToken ct)
    {
        var problem = new ValidationProblemDetails(new Dictionary<string, string[]>
        {
            ["email"] = ["An account with this email already exists."]
        })
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "One or more validation errors occurred."
        };

        httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
        await httpContext.Response.WriteAsJsonAsync(problem, options: null, ProblemJson, ct);
    }

    // 005 FR-008.
    public static Task SendCannotChangeSelfAsync(
        HttpContext httpContext,
        string title,
        CancellationToken ct) =>
        SendAsync(
            httpContext,
            StatusCodes.Status403Forbidden,
            title,
            "Admins can't change their own roles or deactivate their own account. Ask another admin.",
            ct);

    // 005 FR-009.
    public static Task SendLastActiveAdminAsync(HttpContext httpContext, CancellationToken ct) =>
        SendAsync(
            httpContext,
            StatusCodes.Status409Conflict,
            "Last active administrator.",
            "The system must keep at least one active administrator. Make another user an active admin first.",
            ct);

    public static Task SendConcurrentChangeAsync(HttpContext httpContext, CancellationToken ct) =>
        SendAsync(
            httpContext,
            StatusCodes.Status409Conflict,
            "User was changed by another request.",
            "Another admin changed roles or status at the same time, so nothing was saved. Reload and try again.",
            ct);

    public static async Task SendUnknownRoleAsync(HttpContext httpContext, CancellationToken ct)
    {
        var problem = new ValidationProblemDetails(new Dictionary<string, string[]>
        {
            ["roles"] = ["Role must be one of: Admin, Teacher, Student."]
        })
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "One or more validation errors occurred."
        };

        httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
        await httpContext.Response.WriteAsJsonAsync(problem, options: null, ProblemJson, ct);
    }

    private static async Task SendAsync(
        HttpContext httpContext,
        int status,
        string title,
        string detail,
        CancellationToken ct)
    {
        httpContext.Response.StatusCode = status;

        await httpContext.Response.WriteAsJsonAsync(
            new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = detail
            },
            options: null,
            ProblemJson,
            ct);
    }
}

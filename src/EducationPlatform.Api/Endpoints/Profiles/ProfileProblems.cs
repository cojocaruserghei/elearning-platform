using EducationPlatform.Api.Endpoints.Materials;
using Microsoft.AspNetCore.Mvc;

namespace EducationPlatform.Api.Endpoints.Profiles;

/// <summary>The error responses of the profile endpoints (contracts/profiles-api.md).</summary>
internal static class ProfileProblems
{
    private const string ProblemJson = "application/problem+json";

    public static Task NotFoundAsync(HttpContext httpContext, CancellationToken ct) =>
        CourseContentProblems.SendAsync(
            httpContext,
            StatusCodes.Status404NotFound,
            "NotFound",
            "Profile not found.",
            null,
            ct);

    /// <summary>400 with field errors, as the validation pipeline answers.</summary>
    public static async Task FieldErrorsAsync(
        HttpContext httpContext,
        string field,
        IReadOnlyList<string> messages,
        string error,
        CancellationToken ct)
    {
        var problem = new ValidationProblemDetails(new Dictionary<string, string[]> { [field] = [.. messages] })
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "One or more validation errors occurred."
        };
        problem.Extensions["error"] = error;

        httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
        await httpContext.Response.WriteAsJsonAsync(problem, options: null, ProblemJson, ct);
    }
}

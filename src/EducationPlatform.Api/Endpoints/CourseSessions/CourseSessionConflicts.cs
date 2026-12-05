using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace EducationPlatform.Api.Endpoints.CourseSessions;

/// <summary>
/// The 409 responses shared by the commands that change an existing session.
/// </summary>
internal static class CourseSessionConflicts
{
    // 003 FR-002.
    public static Task SendCourseArchivedAsync(HttpContext httpContext, CancellationToken ct) =>
        SendAsync(
            httpContext,
            "Course is archived.",
            "Sessions of an archived course cannot be changed.",
            ct);

    // 001 FR-006a: the later of two racing saves fails and changes nothing.
    public static Task SendConcurrentChangeAsync(HttpContext httpContext, CancellationToken ct) =>
        SendAsync(
            httpContext,
            "Session was changed by another request.",
            "The session or its course changed while this request was running, so nothing was saved. Reload and try again.",
            ct);

    private static async Task SendAsync(
        HttpContext httpContext,
        string title,
        string detail,
        CancellationToken ct)
    {
        httpContext.Response.StatusCode = StatusCodes.Status409Conflict;

        await httpContext.Response.WriteAsJsonAsync(
            new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = title,
                Detail = detail
            },
            ct);
    }
}

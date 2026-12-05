using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace EducationPlatform.Api.Endpoints.CourseSessions;

/// <summary>
/// The 409 responses of the session commands, all ProblemDetails with a title and detail.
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

    // 003 FR-005 (Gap 3): the session's status doesn't allow the command.
    public static Task SendInvalidStatusAsync(
        HttpContext httpContext,
        string title,
        string detail,
        CancellationToken ct) =>
        SendAsync(httpContext, title, detail, ct);

    // 003 FR-005a.
    public static Task SendOutsideStartWindowAsync(HttpContext httpContext, CancellationToken ct) =>
        SendAsync(
            httpContext,
            "Session is outside its start window.",
            "A session can be started from 15 minutes before its start time until its end time.",
            ct);

    // 003 FR-003b.
    public static Task SendScheduleOverlapAsync(HttpContext httpContext, CancellationToken ct) =>
        SendAsync(
            httpContext,
            "Session overlaps another session.",
            "The course's teacher already has a scheduled or live session during this time.",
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

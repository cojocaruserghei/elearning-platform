using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace EducationPlatform.Api.Endpoints.LiveClassrooms;

/// <summary>The error responses of the classroom endpoints, all ProblemDetails (004 Gap 9).</summary>
internal static class ClassroomProblems
{
    public static Task SendForbiddenAsync(HttpContext httpContext, CancellationToken ct) =>
        SendAsync(
            httpContext,
            StatusCodes.Status403Forbidden,
            "Classroom is not available to you.",
            "Only admins, the course's teacher and its actively enrolled students can use this classroom.",
            ct);

    // 004 FR-011a.
    public static Task SendParticipantRemovedAsync(HttpContext httpContext, CancellationToken ct) =>
        SendAsync(
            httpContext,
            StatusCodes.Status403Forbidden,
            "You were removed from this classroom.",
            "A moderator removed you from this classroom. Only a moderator can let you back in.",
            ct);

    public static Task SendNotFoundAsync(HttpContext httpContext, CancellationToken ct) =>
        SendAsync(
            httpContext,
            StatusCodes.Status404NotFound,
            "Classroom not found.",
            "No classroom exists with this ID.",
            ct);

    // 004 FR-005.
    public static Task SendClosedAsync(HttpContext httpContext, CancellationToken ct) =>
        SendAsync(
            httpContext,
            StatusCodes.Status409Conflict,
            "Classroom is closed.",
            "The session has ended, so the classroom can't be joined. Its chat can still be read.",
            ct);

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
            ct);
    }
}

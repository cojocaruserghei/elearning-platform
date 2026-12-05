using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace EducationPlatform.Api.Endpoints.CourseInvitations;

/// <summary>
/// The fixed ProblemDetails texts of spec 008 (contracts/course-invitations-api.md "Error texts"). The
/// frontend maps each <c>detail</c> to a translation key, so the texts must not change.
/// </summary>
internal static class InvitationConflicts
{
    public const string NotPublished = "Course is not published.";
    public const string Started = "Course has already started.";
    public const string ConcurrentChange = "Invitations changed while sending. Try again.";
    public const string DailyLimit = "Daily invitation limit reached for this course.";
    public const string NotPending = "Invitation is not pending.";
    public const string NotValid = "This invitation is no longer valid.";
    public const string OtherEmail = "This invitation is for another email address.";

    public static Task SendConflictAsync(HttpContext httpContext, string detail, CancellationToken ct) =>
        SendAsync(httpContext, StatusCodes.Status409Conflict, "Conflict", detail, null, ct);

    public static Task SendForbiddenAsync(HttpContext httpContext, string detail, CancellationToken ct) =>
        SendAsync(httpContext, StatusCodes.Status403Forbidden, "Forbidden", detail, null, ct);

    public static Task SendDailyLimitAsync(HttpContext httpContext, int remainingToday, CancellationToken ct) =>
        SendAsync(
            httpContext,
            StatusCodes.Status429TooManyRequests,
            "Too many invitations",
            DailyLimit,
            new Dictionary<string, object?> { ["remainingToday"] = remainingToday },
            ct);

    private static async Task SendAsync(
        HttpContext httpContext,
        int status,
        string title,
        string detail,
        IDictionary<string, object?>? extensions,
        CancellationToken ct)
    {
        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail
        };

        foreach (var (key, value) in extensions ?? new Dictionary<string, object?>())
        {
            problem.Extensions[key] = value;
        }

        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(problem, ct);
    }
}

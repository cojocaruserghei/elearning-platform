using EducationPlatform.Api.Endpoints.Materials;

namespace EducationPlatform.Api.Endpoints.Questions;

/// <summary>
/// The error responses of the question endpoints, with the code in <c>extensions.error</c>
/// (029 contracts/questions-api.md).
/// </summary>
internal static class QuestionProblems
{
    /// <summary>The same body in every case, so it never tells whether a question exists (FR-020).</summary>
    public static Task NotFoundAsync(HttpContext httpContext, CancellationToken ct) =>
        CourseContentProblems.NotFoundAsync(httpContext, ct);

    public static Task CourseNotPublishedAsync(HttpContext httpContext, CancellationToken ct) =>
        ConflictAsync(
            httpContext,
            "CourseNotPublished",
            "Course is not published.",
            "Students can ask and write only in a published course.",
            ct);

    public static Task CourseArchivedAsync(HttpContext httpContext, CancellationToken ct) =>
        ConflictAsync(
            httpContext,
            "CourseArchived",
            "Course is archived.",
            "The questions of an archived course are read-only.",
            ct);

    public static Task StudentNotEnrolledAsync(HttpContext httpContext, CancellationToken ct) =>
        ConflictAsync(
            httpContext,
            "StudentNotEnrolled",
            "Student is not enrolled.",
            "The student is no longer enrolled in the course.",
            ct);

    public static Task ConflictAsync(
        HttpContext httpContext,
        string error,
        string title,
        string detail,
        CancellationToken ct) =>
        SendAsync(httpContext, StatusCodes.Status409Conflict, error, title, detail, ct);

    public static Task SendAsync(
        HttpContext httpContext,
        int status,
        string error,
        string title,
        string detail,
        CancellationToken ct) =>
        CourseContentProblems.SendAsync(httpContext, status, error, title, detail, ct);
}

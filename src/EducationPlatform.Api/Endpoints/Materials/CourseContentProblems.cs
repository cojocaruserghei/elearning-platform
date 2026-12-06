using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace EducationPlatform.Api.Endpoints.Materials;

/// <summary>
/// The error responses of the materials and FAQ endpoints: <c>ProblemDetails</c> with the error code in
/// <c>extensions.error</c> (contracts/materials-api.md, contracts/faq-api.md).
/// </summary>
internal static class CourseContentProblems
{
    public static Task NotFoundAsync(HttpContext httpContext, CancellationToken ct) =>
        SendAsync(httpContext, StatusCodes.Status404NotFound, "NotFound", "Not found.", null, ct);

    public static Task ForbiddenAsync(HttpContext httpContext, CancellationToken ct) =>
        SendAsync(
            httpContext,
            StatusCodes.Status403Forbidden,
            "Forbidden",
            "Not allowed.",
            "Only the course's teacher or an administrator can change its content.",
            ct);

    public static Task CourseArchivedAsync(HttpContext httpContext, CancellationToken ct) =>
        SendAsync(
            httpContext,
            StatusCodes.Status409Conflict,
            "CourseArchived",
            "Course is archived.",
            "The content of an archived course cannot be changed.",
            ct);

    public static async Task SendAsync(
        HttpContext httpContext,
        int status,
        string error,
        string title,
        string? detail,
        CancellationToken ct,
        IReadOnlyDictionary<string, object?>? extensions = null)
    {
        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail
        };
        problem.Extensions["error"] = error;
        foreach (var (key, value) in extensions ?? new Dictionary<string, object?>())
        {
            problem.Extensions[key] = value;
        }

        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(problem, ct);
    }
}

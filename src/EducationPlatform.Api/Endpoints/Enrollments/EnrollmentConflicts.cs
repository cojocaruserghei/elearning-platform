using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace EducationPlatform.Api.Endpoints.Enrollments;

/// <summary>409 ProblemDetails responses shared by the staff enrollment endpoints (FR-010).</summary>
internal static class EnrollmentConflicts
{
    public static async Task SendAsync(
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

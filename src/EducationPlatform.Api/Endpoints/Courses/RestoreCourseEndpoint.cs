using EducationPlatform.Api.Endpoints.Courses.DTO;
using EducationPlatform.Application.Courses.UseCases.Commands.RestoreCourse;
using FastEndpoints;
using MediatR;
using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace EducationPlatform.Api.Endpoints.Courses;

public sealed class RestoreCourseEndpoint(ISender sender)
    : Endpoint<RestoreCourseRequest, GetCourseByIdResponse>
{
    public override void Configure()
    {
        Post("/api/courses/{id:guid}/restore");
        Policies("AdminOnly");
    }

    public override async Task HandleAsync(
        RestoreCourseRequest request,
        CancellationToken ct)
    {
        var result = await sender.Send(
            new RestoreCourseCommand(request.Id),
            ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case RestoreCourseError.NotFound:
                    await Send.NotFoundAsync(ct);
                    return;

                case RestoreCourseError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                case RestoreCourseError.InvalidStatus:
                    HttpContext.Response.StatusCode = StatusCodes.Status409Conflict;

                    await HttpContext.Response.WriteAsJsonAsync(
                        new ProblemDetails
                        {
                            Status = StatusCodes.Status409Conflict,
                            Title = "Course cannot be restored.",
                            Detail = "Only archived courses can be restored."
                        },
                        ct);
                    return;

                default:
                    throw new InvalidOperationException(
                        $"Unexpected restore course error: {result.Error}");
            }
        }

        var course = result.Course!;

        await Send.OkAsync(
            new GetCourseByIdResponse(
                course.Id,
                course.Title,
                course.Description,
                course.TeacherId,
                course.Status.ToString(),
                course.CreatedAt,
                course.UpdatedAt),
            ct);
    }
}

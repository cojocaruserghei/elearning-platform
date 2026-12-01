
using EducationPlatform.Api.Endpoints.Courses.DTO;
using EducationPlatform.Application.Courses.UseCases.Commands.UpdateCourseDetails;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace EducationPlatform.Api.Endpoints.Courses;

public sealed class UpdateCourseDetailsEndpoint(ISender sender)
    : Endpoint<UpdateCourseDetailsRequest, UpdateCourseDetailsResponse>
{
    public override void Configure()
    {
        Put("/api/courses/{id:guid}");
        Policies("TeacherOrAdmin");
    }

    public override async Task HandleAsync(
        UpdateCourseDetailsRequest request,
        CancellationToken ct)
    {
        var result = await sender.Send(
            new UpdateCourseDetailsCommand(
                request.Id,
                request.Title,
                request.Description),
            ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case UpdateCourseDetailsError.NotFound:
                    await Send.NotFoundAsync(ct);
                    return;

                case UpdateCourseDetailsError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                case UpdateCourseDetailsError.Archived:
                    HttpContext.Response.StatusCode =
                        StatusCodes.Status409Conflict;

                    await HttpContext.Response.WriteAsJsonAsync(
                        new ProblemDetails
                        {
                            Status = StatusCodes.Status409Conflict,
                            Title = "Course cannot be modified.",
                            Detail = "Archived courses cannot be modified."
                        },
                        ct);
                    return;
                default:
                    throw new InvalidOperationException(
                        $"Unexpected update course error: {result.Error}");
            }
        }

        var course = result.Course!;

        var response = new UpdateCourseDetailsResponse(
            course.Id,
            course.Title,
            course.Description,
            course.TeacherId,
            course.Status.ToString(),
            course.CreatedAt,
            course.UpdatedAt);

        await Send.OkAsync(response, ct);
    }
}

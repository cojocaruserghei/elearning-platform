using EducationPlatform.Api.Endpoints.Courses.DTO;
using EducationPlatform.Application.Courses.UseCases.Commands.PublishCourse;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace EducationPlatform.Api.Endpoints.Courses;

public sealed class PublishCourseEndpoint(ISender sender)
    : Endpoint<PublishCourseRequest, GetCourseByIdResponse>
{
    public override void Configure()
    {
        Post("/api/courses/{id:guid}/publish");
        Policies("TeacherOrAdmin");
    }

    public override async Task HandleAsync(
        PublishCourseRequest request,
        CancellationToken ct)
    {
        var result = await sender.Send(
            new PublishCourseCommand(request.Id),
            ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case PublishCourseError.NotFound:
                    await Send.NotFoundAsync(ct);
                    return;

                case PublishCourseError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                case PublishCourseError.InvalidStatus:
                    HttpContext.Response.StatusCode =
                        StatusCodes.Status409Conflict;

                    await HttpContext.Response.WriteAsJsonAsync(
                        new ProblemDetails
                        {
                            Status = StatusCodes.Status409Conflict,
                            Title = "Course cannot be published.",
                            Detail = "Only draft courses can be published."
                        },
                        ct);
                    return;
                default:
                    throw new InvalidOperationException($"Unexpected publish course error: {result.Error}");
            }
        }

        var course = result.Course!;

        var response = new GetCourseByIdResponse(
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

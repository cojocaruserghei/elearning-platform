
using EducationPlatform.Api.Endpoints.Courses.DTO;
using EducationPlatform.Application.Courses.UseCases.Commands.ArchiveCourse;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace EducationPlatform.Api.Endpoints.Courses;

public sealed class ArchiveCourseEndpoint(ISender sender)
    : Endpoint<PublishCourseRequest, GetCourseByIdResponse>
{
    public override void Configure()
    {
        Post("/api/courses/{id:guid}/archive");
        Policies("TeacherOrAdmin");
    }

    public override async Task HandleAsync(
        PublishCourseRequest request,
        CancellationToken ct)
    {
        var result = await sender.Send(
            new ArchiveCourseCommand(request.Id),
            ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case ArchiveCourseError.NotFound:
                    await Send.NotFoundAsync(ct);
                    return;

                case ArchiveCourseError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                case ArchiveCourseError.InvalidStatus:
                    await SendConflictAsync(
                        "The course is already archived.",
                        ct);
                    return;

                case ArchiveCourseError.SessionLive:
                    await SendConflictAsync(
                        "Complete the live session before archiving the course.",
                        ct);
                    return;

                case ArchiveCourseError.ConcurrentChange:
                    await SendConflictAsync(
                        "The course's sessions changed while it was being archived. Try again.",
                        ct);
                    return;

                default:
                    throw new InvalidOperationException(
                        $"Unexpected archive course error: {result.Error}");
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

    private async Task SendConflictAsync(
        string detail,
        CancellationToken ct)
    {
        HttpContext.Response.StatusCode = StatusCodes.Status409Conflict;

        await HttpContext.Response.WriteAsJsonAsync(
            new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Course cannot be archived.",
                Detail = detail
            },
            ct);
    }
}

using EducationPlatform.Api.Endpoints.Courses.DTO;
using EducationPlatform.Application.Courses.UseCases.Commands.DeleteCourse;
using FastEndpoints;
using MediatR;
using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace EducationPlatform.Api.Endpoints.Courses;

public sealed class DeleteCourseEndpoint(ISender sender)
    : Endpoint<DeleteCourseRequest>
{
    public override void Configure()
    {
        Delete("/api/courses/{id:guid}");
        Policies("TeacherOrAdmin");
    }

    public override async Task HandleAsync(
        DeleteCourseRequest request,
        CancellationToken ct)
    {
        var result = await sender.Send(
            new DeleteCourseCommand(request.Id),
            ct);

        if (result.Succeeded)
        {
            await Send.NoContentAsync(ct);
            return;
        }

        switch (result.Error)
        {
            case DeleteCourseError.NotFound:
                await Send.NotFoundAsync(ct);
                return;

            case DeleteCourseError.Forbidden:
                await Send.ForbiddenAsync(ct);
                return;

            case DeleteCourseError.HasContent:
                await SendConflictAsync(
                    "Course has content; archive it instead.",
                    ct);
                return;

            case DeleteCourseError.InvalidStatus:
                await SendConflictAsync(
                    "Only draft courses can be deleted.",
                    ct);
                return;

            default:
                throw new InvalidOperationException(
                    $"Unexpected delete course error: {result.Error}");
        }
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
                Title = "Course cannot be deleted.",
                Detail = detail
            },
            ct);
    }
}

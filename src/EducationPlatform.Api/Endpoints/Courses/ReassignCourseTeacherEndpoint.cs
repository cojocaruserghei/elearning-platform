using EducationPlatform.Api.Endpoints.Courses.DTO;
using EducationPlatform.Application.Courses.UseCases.Commands.ReassignCourseTeacher;
using FastEndpoints;
using MediatR;
using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace EducationPlatform.Api.Endpoints.Courses;

public sealed class ReassignCourseTeacherEndpoint(ISender sender)
    : Endpoint<ReassignCourseTeacherRequest, GetCourseByIdResponse>
{
    public override void Configure()
    {
        Put("/api/courses/{id:guid}/teacher");
        Policies("AdminOnly");
    }

    public override async Task HandleAsync(
        ReassignCourseTeacherRequest request,
        CancellationToken ct)
    {
        var result = await sender.Send(
            new ReassignCourseTeacherCommand(request.Id, request.TeacherId),
            ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case ReassignCourseTeacherError.NotFound:
                    await Send.NotFoundAsync(ct);
                    return;

                case ReassignCourseTeacherError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                case ReassignCourseTeacherError.InvalidTeacher:
                    await SendProblemAsync(
                        StatusCodes.Status400BadRequest,
                        "The assigned teacher does not exist, is inactive, or does not have the Teacher role.",
                        ct);
                    return;

                case ReassignCourseTeacherError.SameTeacher:
                    await SendProblemAsync(
                        StatusCodes.Status400BadRequest,
                        "The course already has this teacher.",
                        ct);
                    return;

                case ReassignCourseTeacherError.SessionLive:
                    await SendProblemAsync(
                        StatusCodes.Status409Conflict,
                        "Complete the live session before changing the teacher.",
                        ct);
                    return;

                case ReassignCourseTeacherError.Archived:
                    await SendProblemAsync(
                        StatusCodes.Status409Conflict,
                        "Archived courses cannot be modified.",
                        ct);
                    return;

                default:
                    throw new InvalidOperationException(
                        $"Unexpected reassign course teacher error: {result.Error}");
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
                course.UpdatedAt,
                TeacherDisplayName: result.TeacherDisplayName,
                TeacherIsActive: true),
            ct);
    }

    private async Task SendProblemAsync(int status, string detail, CancellationToken ct)
    {
        HttpContext.Response.StatusCode = status;

        await HttpContext.Response.WriteAsJsonAsync(
            new ProblemDetails
            {
                Status = status,
                Title = "Course teacher cannot be changed.",
                Detail = detail
            },
            ct);
    }
}

using EducationPlatform.Api.Endpoints.Courses.DTO;
using EducationPlatform.Application.Courses.UseCases.Commands.CreateCourse;
using FastEndpoints;
using MediatR;
using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace EducationPlatform.Api.Endpoints.Courses;

public sealed class CreateCourseEndpoint(ISender sender)
    : Endpoint<CreateCourseRequest, CreateCourseResponse>
{
    public override void Configure()
    {
        Post("/api/courses");
        Policies("TeacherOrAdmin");
    }

    public override async Task HandleAsync(
        CreateCourseRequest request,
        CancellationToken ct)
    {
        var command = new CreateCourseCommand(
            request.Title,
            request.Description,
            request.TeacherId);

        var result = await sender.Send(command, ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case CreateCourseError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                case CreateCourseError.TeacherRequired:
                    await SendBadRequestAsync(
                        "An administrator must specify a teacher.",
                        ct);
                    return;

                case CreateCourseError.TeacherAssignmentNotAllowed:
                    await SendBadRequestAsync(
                        "Teachers cannot assign courses to other users.",
                        ct);
                    return;

                case CreateCourseError.InvalidTeacher:
                    await SendBadRequestAsync(
                        "The assigned teacher does not exist, is inactive, or does not have the Teacher role.",
                        ct);
                    return;

                default:
                    throw new InvalidOperationException(
                        $"Unexpected create course error: {result.Error}");
            }
        }

        var course = result.Course!;

        var response = new CreateCourseResponse(
            course.Id,
            course.Title,
            course.Description,
            course.TeacherId,
            course.Status.ToString(),
            course.CreatedAt,
            course.UpdatedAt);

        HttpContext.Response.StatusCode = StatusCodes.Status201Created;
        HttpContext.Response.Headers.Location = $"/api/courses/{course.Id}";

        await HttpContext.Response.WriteAsJsonAsync(response, ct);
    }

    private async Task SendBadRequestAsync(
        string detail,
        CancellationToken ct)
    {
        HttpContext.Response.StatusCode = StatusCodes.Status400BadRequest;

        await HttpContext.Response.WriteAsJsonAsync(
            new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Course cannot be created.",
                Detail = detail
            },
            ct);
    }
}

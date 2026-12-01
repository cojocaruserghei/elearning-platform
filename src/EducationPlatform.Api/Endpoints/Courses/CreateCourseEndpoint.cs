using EducationPlatform.Api.Endpoints.Courses.DTO;
using EducationPlatform.Application.Courses.UseCases.Commands.CreateCourse;
using FastEndpoints;
using MediatR;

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
            await Send.ErrorsAsync(
                StatusCodes.Status400BadRequest,
                ct);
            return;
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

        await Send.CreatedAtAsync(
            $"/api/courses/{course.Id}",
            response,
            cancellation: ct);
    }
}

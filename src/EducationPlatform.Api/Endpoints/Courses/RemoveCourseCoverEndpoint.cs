using EducationPlatform.Api.Endpoints.Courses.DTO;
using EducationPlatform.Api.Endpoints.Materials;
using EducationPlatform.Application.Courses.Covers.UseCases.Commands.RemoveCourseCover;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Courses;

/// <summary>
/// <c>DELETE /api/courses/{id}/cover</c> (019 contracts/course-cover-api.md). 204 also when there is no
/// cover; a pending upload is dropped too.
/// </summary>
public sealed class RemoveCourseCoverEndpoint(ISender sender) : Endpoint<RemoveCourseCoverRequest>
{
    public override void Configure()
    {
        Delete("/api/courses/{id:guid}/cover");
        Policies("TeacherOrAdmin");
    }

    public override async Task HandleAsync(RemoveCourseCoverRequest req, CancellationToken ct)
    {
        var result = await sender.Send(new RemoveCourseCoverCommand(req.Id), ct);

        switch (result.Error)
        {
            case null:
                await Send.NoContentAsync(ct);
                return;

            case RemoveCourseCoverError.NotFound:
                await CourseContentProblems.NotFoundAsync(HttpContext, ct);
                return;

            case RemoveCourseCoverError.Forbidden:
                await CourseContentProblems.ForbiddenAsync(HttpContext, ct);
                return;

            default:
                throw new InvalidOperationException($"Unexpected remove cover error: {result.Error}");
        }
    }
}

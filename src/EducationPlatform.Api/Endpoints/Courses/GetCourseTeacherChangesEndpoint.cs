using EducationPlatform.Api.Endpoints.Courses.DTO;
using EducationPlatform.Application.Courses.UseCases.Queries.GetCourseTeacherChanges;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Courses;

/// <summary>027 FR-015: an Admin reads the course's teacher-change history.</summary>
public sealed class GetCourseTeacherChangesEndpoint(ISender sender)
    : Endpoint<GetCourseTeacherChangesRequest, GetCourseTeacherChangesResponse>
{
    public override void Configure()
    {
        Get("/api/courses/{id:guid}/teacher-changes");
        Policies("AdminOnly");
    }

    public override async Task HandleAsync(GetCourseTeacherChangesRequest req, CancellationToken ct)
    {
        var result = await sender.Send(new GetCourseTeacherChangesQuery(req.Id), ct);

        if (result.Succeeded)
        {
            await Send.OkAsync(GetCourseTeacherChangesResponse.From(result.Items!), ct);
            return;
        }

        switch (result.Error)
        {
            case GetCourseTeacherChangesError.Forbidden:
                await Send.ForbiddenAsync(ct);
                return;

            case GetCourseTeacherChangesError.NotFound:
                await Send.NotFoundAsync(ct);
                return;

            default:
                throw new InvalidOperationException($"Unexpected teacher changes error: {result.Error}.");
        }
    }
}

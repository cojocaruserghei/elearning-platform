using EducationPlatform.Api.Endpoints.Materials;
using EducationPlatform.Api.Endpoints.Recordings.DTO;
using EducationPlatform.Application.Recordings.UseCases.Queries.GetCourseRecordings;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Recordings;

/// <summary><c>GET /api/courses/{courseId}/recordings</c> (spec 013 US2). Readers only; others get 404.</summary>
public sealed class GetCourseRecordingsEndpoint(ISender sender) : EndpointWithoutRequest<CourseRecordingsResponse>
{
    public override void Configure()
    {
        Get("/api/courses/{CourseId:guid}/recordings");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await sender.Send(new GetCourseRecordingsQuery(Route<Guid>("CourseId")), ct);

        switch (result.Error)
        {
            case null:
                await Send.OkAsync(
                    new CourseRecordingsResponse([.. result.Recordings.Select(RecordingItemResponse.From)]),
                    ct);
                return;

            case GetCourseRecordingsError.NotFound:
                await CourseContentProblems.NotFoundAsync(HttpContext, ct);
                return;

            default:
                throw new InvalidOperationException($"Unexpected course recordings error: {result.Error}");
        }
    }
}

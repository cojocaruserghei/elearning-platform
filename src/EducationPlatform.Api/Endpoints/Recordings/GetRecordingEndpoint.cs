using EducationPlatform.Api.Endpoints.Materials;
using EducationPlatform.Api.Endpoints.Recordings.DTO;
using EducationPlatform.Application.Recordings.UseCases.Queries.GetRecording;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Recordings;

/// <summary><c>GET /api/recordings/{recordingId}</c>: the player page header (contracts/recordings-api.md).</summary>
public sealed class GetRecordingEndpoint(ISender sender) : EndpointWithoutRequest<RecordingResponse>
{
    public override void Configure()
    {
        Get("/api/recordings/{RecordingId:guid}");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await sender.Send(new GetRecordingQuery(Route<Guid>("RecordingId")), ct);

        switch (result.Error)
        {
            case null:
                var item = result.Recording!;
                await Send.OkAsync(
                    new RecordingResponse(
                        item.Id,
                        item.SessionId,
                        item.SessionTitle,
                        item.Status.ToString(),
                        item.StartedAt,
                        item.EndedAt,
                        item.DurationSeconds,
                        result.CourseId,
                        result.CourseTitle!),
                    ct);
                return;

            case GetRecordingError.NotFound:
                await CourseContentProblems.NotFoundAsync(HttpContext, ct);
                return;

            default:
                throw new InvalidOperationException($"Unexpected recording error: {result.Error}");
        }
    }
}

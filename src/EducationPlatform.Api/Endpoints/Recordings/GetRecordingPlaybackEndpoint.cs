using EducationPlatform.Api.Endpoints.Materials;
using EducationPlatform.Api.Endpoints.Recordings.DTO;
using EducationPlatform.Application.Recordings.UseCases.Queries.GetRecordingPlayback;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Recordings;

/// <summary>
/// <c>GET /api/recordings/{recordingId}/playback</c> (FR-005, research R7). The playlist URL is absolute,
/// built from the request's scheme and host, and sent as <see cref="Uri.AbsoluteUri"/> so the token stays
/// escaped. It is never logged.
/// </summary>
public sealed class GetRecordingPlaybackEndpoint(ISender sender) : EndpointWithoutRequest<RecordingPlaybackResponse>
{
    public override void Configure()
    {
        Get("/api/recordings/{RecordingId:guid}/playback");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var recordingId = Route<Guid>("RecordingId");
        var result = await sender.Send(new GetRecordingPlaybackQuery(recordingId), ct);

        switch (result.Error)
        {
            case null:
                await Send.OkAsync(
                    new RecordingPlaybackResponse(
                        PlaylistUrl(HttpContext.Request, recordingId, result.Token!).AbsoluteUri,
                        result.ExpiresAt,
                        result.StartedAt),
                    ct);
                return;

            case GetRecordingPlaybackError.NotFound:
                await CourseContentProblems.NotFoundAsync(HttpContext, ct);
                return;

            case GetRecordingPlaybackError.RecordingNotReady:
                await CourseContentProblems.SendAsync(
                    HttpContext,
                    StatusCodes.Status409Conflict,
                    "RecordingNotReady",
                    "Recording is not ready.",
                    "The recording is still in progress, being processed, or failed.",
                    ct);
                return;

            default:
                throw new InvalidOperationException($"Unexpected recording playback error: {result.Error}");
        }
    }

    internal static Uri PlaylistUrl(HttpRequest request, Guid recordingId, string token) =>
        new UriBuilder(request.Scheme, request.Host.Host, request.Host.Port ?? -1)
        {
            Path = $"{request.PathBase}/api/recordings/{recordingId:D}/playlist.m3u8",
            Query = $"token={Uri.EscapeDataString(token)}"
        }.Uri;
}

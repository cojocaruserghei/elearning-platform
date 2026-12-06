using EducationPlatform.Application.Recordings.Services;
using EducationPlatform.Application.Recordings.UseCases.Queries.GetRecordingPlaylist;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Recordings;

/// <summary>
/// <c>GET /api/recordings/{recordingId}/playlist.m3u8?token=…</c>, anonymous: the token from
/// <see cref="GetRecordingPlaybackEndpoint"/> is the credential (research R7). Builds no URL from user
/// input; 401 with an empty body for a bad token. Not cached, because the segment links expire.
/// </summary>
public sealed class GetRecordingPlaylistEndpoint(ISender sender) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Get("/api/recordings/{RecordingId:guid}/playlist.m3u8");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await sender.Send(
            new GetRecordingPlaylistQuery(Route<Guid>("RecordingId"), Query<string>("token", isRequired: false)),
            ct);

        HttpContext.Response.Headers.CacheControl = "no-store";

        switch (result.Error)
        {
            case null:
                await Send.StringAsync(result.Playlist!, StatusCodes.Status200OK, RecordingOptions.PlaylistContentType, ct);
                return;

            case GetRecordingPlaylistError.InvalidToken:
                await Send.UnauthorizedAsync(ct);
                return;

            case GetRecordingPlaylistError.NotFound:
                await Send.NotFoundAsync(ct);
                return;

            default:
                throw new InvalidOperationException($"Unexpected recording playlist error: {result.Error}");
        }
    }
}

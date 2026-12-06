using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Recordings.Interfaces;
using EducationPlatform.Application.Recordings.Services;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.Recordings.UseCases.Queries.GetRecordingPlaylist;

/// <summary>
/// The stored playlist with every segment replaced by a signed storage URL that lives as long as the token
/// (research R7). Reader access was checked when the token was issued; the token, the playlist and the
/// signed URLs are never logged.
/// </summary>
public sealed class GetRecordingPlaylistQueryHandler(
    IPlaybackTokenSigner signer,
    ISessionRecordingRepository recordings,
    IFileStorage storage,
    PlaylistRewriter rewriter,
    TimeProvider timeProvider)
    : IRequestHandler<GetRecordingPlaylistQuery, GetRecordingPlaylistResult>
{
    public async Task<GetRecordingPlaylistResult> Handle(GetRecordingPlaylistQuery request, CancellationToken cancellationToken)
    {
        var lifetime = TimeSpan.Zero;
        if (!signer.TryRead(request.Token, out var token) ||
            token.RecordingId != request.RecordingId ||
            (lifetime = token.ExpiresAt - timeProvider.GetUtcNow()) <= TimeSpan.Zero)
        {
            return GetRecordingPlaylistResult.Failure(GetRecordingPlaylistError.InvalidToken);
        }

        var context = await recordings.GetContextAsync(request.RecordingId, cancellationToken);
        var recording = context?.Recording;
        if (recording is not { Status: RecordingStatus.Ready, PlaylistKey: { } playlistKey })
        {
            return GetRecordingPlaylistResult.Failure(GetRecordingPlaylistError.NotFound);
        }

        PlaylistRewrite? rewrite;
        try
        {
            await using var stream = await storage.OpenReadAsync(playlistKey, cancellationToken);
            using var reader = new StreamReader(stream);
            rewrite = rewriter.Rewrite(reader, recording.StorageKeyPrefix, lifetime);
        }
        catch (FileNotFoundException)
        {
            return GetRecordingPlaylistResult.Failure(GetRecordingPlaylistError.NotFound);
        }

        return rewrite is null
            ? GetRecordingPlaylistResult.Failure(GetRecordingPlaylistError.NotFound)
            : GetRecordingPlaylistResult.Success(rewrite.Content);
    }
}

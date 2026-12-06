using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Recordings.Interfaces;
using EducationPlatform.Application.Recordings.Models;
using EducationPlatform.Application.Recordings.Services;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.Recordings.UseCases.Queries.GetRecordingPlayback;

/// <summary>
/// A playback token for a Ready recording, valid for <see cref="RecordingOptions.PlaybackLinkLifetime"/>
/// (FR-005, research R7), and the chat time base.
/// </summary>
public sealed class GetRecordingPlaybackQueryHandler(
    RecordingReadAccess readAccess,
    IPlaybackTokenSigner signer,
    RecordingOptions options,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
    : IRequestHandler<GetRecordingPlaybackQuery, GetRecordingPlaybackResult>
{
    public async Task<GetRecordingPlaybackResult> Handle(GetRecordingPlaybackQuery request, CancellationToken cancellationToken)
    {
        var read = await readAccess.GetAsync(request.RecordingId, cancellationToken);
        if (read is null || currentUser.UserId is not { } userId)
        {
            return GetRecordingPlaybackResult.Failure(GetRecordingPlaybackError.NotFound);
        }

        var recording = read.Recording;
        if (recording.Status != RecordingStatus.Ready)
        {
            return GetRecordingPlaybackResult.Failure(GetRecordingPlaybackError.RecordingNotReady);
        }

        // Whole seconds: the token carries Unix seconds.
        var now = timeProvider.GetUtcNow();
        var expiresAt = DateTimeOffset.FromUnixTimeSeconds((now + options.PlaybackLinkLifetime).ToUnixTimeSeconds());
        var token = signer.Sign(new PlaybackToken(recording.Id, userId, expiresAt));

        return GetRecordingPlaybackResult.Success(token, expiresAt, recording.StartedAt);
    }
}

using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.Recordings.Interfaces;
using EducationPlatform.Application.Recordings.Models;
using EducationPlatform.Application.Recordings.Services;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Recordings.Jobs;

/// <summary>
/// The sweep for missed webhooks (research R4), every 10 minutes. A Recording or Processing recording whose
/// session is no longer Live, or that has been Processing for more than 10 minutes, is checked with LiveKit
/// and gets the same result as <c>egress_ended</c>. One still Processing after 24 hours, or whose egress
/// LiveKit no longer knows, becomes Failed.
/// </summary>
public sealed class ReconcileRecordingsJob(
    ISessionRecordingRepository recordings,
    ISessionRecorder recorder,
    EgressResultApplier applier,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IRecurringJob
{
    public const string RecurringJobId = "recordings.reconcile";
    public const string Cron = "*/10 * * * *";
    public const int BatchSize = 100;
    public const string NoResultReason = "Recording result was not received.";

    public static readonly TimeSpan CheckProcessingAfter = TimeSpan.FromMinutes(10);
    public static readonly TimeSpan GiveUpAfter = TimeSpan.FromHours(24);

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var changed = new List<(SessionRecording Recording, RecordingStatus Before)>();

        foreach (var recording in await recordings.GetOpenAsync(BatchSize, cancellationToken))
        {
            if (!await ShouldCheckAsync(recording, now, cancellationToken))
            {
                continue;
            }

            var before = recording.Status;
            var status = recording.EgressId is { } egressId
                ? await recorder.GetStatusAsync(egressId, cancellationToken)
                : null;

            if (status is { HasEnded: true })
            {
                await applier.ApplyAsync(recording, status with { Kind = EgressKind.Status }, cancellationToken);
            }
            else if (status is null || now - recording.StartedAt >= GiveUpAfter)
            {
                applier.Fail(recording, NoResultReason);
            }
            else
            {
                continue;
            }

            changed.Add((recording, before));
        }

        if (changed.Count == 0)
        {
            return;
        }

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            // A webhook won the race; the next run looks again.
            return;
        }

        foreach (var (recording, before) in changed)
        {
            await applier.NotifyStateAsync(recording, before, cancellationToken);
        }
    }

    private async Task<bool> ShouldCheckAsync(SessionRecording recording, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (recording.Status == RecordingStatus.Processing && now - recording.StartedAt >= CheckProcessingAfter)
        {
            return true;
        }

        var session = await recordings.GetSessionInfoAsync(recording.CourseSessionId, cancellationToken);
        return session?.Status != CourseSessionStatus.Live;
    }
}

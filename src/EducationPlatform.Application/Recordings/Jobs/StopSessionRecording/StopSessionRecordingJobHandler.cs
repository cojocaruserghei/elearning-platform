using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.Recordings.Interfaces;
using EducationPlatform.Application.Recordings.Services;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Recordings.Jobs.StopSessionRecording;

/// <summary>
/// Stops the session's egress and marks the recording Processing (research R2). An egress LiveKit no longer
/// knows, or that already ended, leaves the row for the webhook or the sweep. No recording in progress is a
/// no-op, so a re-run is safe. A recorder error is not caught, so the job is retried; deleting the room 5
/// minutes later ends the egress anyway.
/// </summary>
public sealed class StopSessionRecordingJobHandler(
    ISessionRecordingRepository recordings,
    ISessionRecorder recorder,
    EgressResultApplier applier,
    IUnitOfWork unitOfWork)
    : IJobHandler<StopSessionRecordingJob>
{
    public async Task HandleAsync(StopSessionRecordingJob job, CancellationToken cancellationToken)
    {
        var recording = await recordings.GetBySessionIdAsync(job.SessionId, cancellationToken);
        if (recording is not { Status: RecordingStatus.Recording, EgressId: { } egressId })
        {
            return;
        }

        if (!await recorder.StopAsync(egressId, cancellationToken))
        {
            return;
        }

        recording.MarkProcessing();

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            // The webhook changed the row first; its result stands.
            return;
        }

        await applier.NotifyStateAsync(recording, RecordingStatus.Recording, cancellationToken);
    }
}

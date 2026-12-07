using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.Common.Storage;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Application.Recordings.Interfaces;
using EducationPlatform.Application.Recordings.Models;
using EducationPlatform.Application.Recordings.Services;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace EducationPlatform.Application.Recordings.Jobs.StartSessionRecording;

/// <summary>
/// Starts the egress for a Live session and stores the recording (research R1).
/// <list type="bullet">
/// <item>A recorder failure is caught: the row is stored as Failed and the job succeeds, so the class goes on
/// without a recording (FR-001, SC-002). It isn't retried, because a later retry would record a different
/// part of the class.</item>
/// <item>A database error is not caught, so the job is retried.</item>
/// <item>A session that already has a recording, or is no longer Live, is left alone (idempotent).</item>
/// <item>If the session was completed while the egress was starting (the stop job found no row), the egress
/// is stopped at once and the row is stored as Processing, so the short recording is kept.</item>
/// </list>
/// </summary>
public sealed class StartSessionRecordingJobHandler(
    ISessionRecordingRepository recordings,
    ISessionRecorder recorder,
    IClassroomNotifier classroomNotifier,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILogger<StartSessionRecordingJobHandler> logger)
    : IJobHandler<StartSessionRecordingJob>
{
    public async Task HandleAsync(StartSessionRecordingJob job, CancellationToken cancellationToken)
    {
        var session = await recordings.GetSessionInfoAsync(job.SessionId, cancellationToken);
        if (session is not { Status: CourseSessionStatus.Live, ClassroomId: { } classroomId })
        {
            return;
        }

        if (await recordings.GetBySessionIdAsync(session.SessionId, cancellationToken) is not null)
        {
            return;
        }

        var recordingId = Guid.NewGuid();
        var prefix = StorageKeys.RecordingPrefix(session.CourseId, session.SessionId, recordingId);

        string egressId;
        try
        {
            egressId = await recorder.StartAsync(
                new RecordingStartRequest(recordingId, classroomId, prefix),
                cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            RecordingLog.RecordingStartFailed(logger, exception, recordingId, session.SessionId, session.CourseId);
            await recordings.AddAsync(
                SessionRecording.StartFailed(
                    session.SessionId,
                    recordingId,
                    prefix,
                    $"Egress could not start ({exception.GetType().Name}).",
                    timeProvider.GetUtcNow()),
                cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return;
        }

        var recording = SessionRecording.Start(session.SessionId, recordingId, prefix, egressId, timeProvider.GetUtcNow());

        var now = await recordings.GetSessionInfoAsync(session.SessionId, cancellationToken);
        var stillLive = now?.Status == CourseSessionStatus.Live;
        if (!stillLive)
        {
            await StopAsync(recording, egressId, cancellationToken);
            recording.MarkProcessing();
        }

        await recordings.AddAsync(recording, cancellationToken);
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // Nothing tracks the running egress without its row, and the retry would start a second one.
            // Stop it even when the job was cancelled, then let the job fail and retry.
            if (stillLive)
            {
                await StopAsync(recording, egressId, CancellationToken.None);
            }

            throw;
        }

        RecordingLog.RecordingStarted(logger, recordingId, session.SessionId, session.CourseId);

        if (stillLive)
        {
            await NotifyAsync(classroomId, cancellationToken);
        }
    }

    private async Task StopAsync(SessionRecording recording, string egressId, CancellationToken cancellationToken)
    {
        try
        {
            await recorder.StopAsync(egressId, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Deleting the room (004 FR-014) ends the egress anyway.
            RecordingLog.StopFailed(logger, exception, recording.Id);
        }
    }

    private async Task NotifyAsync(Guid classroomId, CancellationToken cancellationToken)
    {
        try
        {
            await classroomNotifier.RecordingStateChangedAsync(classroomId, isRecording: true, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            RecordingLog.RecordingStateNotSent(logger, exception, classroomId);
        }
    }
}

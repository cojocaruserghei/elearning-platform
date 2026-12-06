using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Application.Notifications;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Application.Notifications.Payloads;
using EducationPlatform.Application.Recordings.Interfaces;
using EducationPlatform.Application.Recordings.Models;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace EducationPlatform.Application.Recordings.Services;

/// <summary>
/// Applies an egress event to its recording (contracts/livekit-webhook.md), for the webhook and the sweep.
/// Changes the tracked entity and adds the <c>RecordingAvailable</c> notifications to the unit of work; the
/// caller saves, then calls <see cref="NotifyStateAsync"/>.
/// </summary>
public sealed class EgressResultApplier(
    ISessionRecordingRepository recordings,
    ICourseRepository courses,
    IEnrollmentRepository enrollments,
    INotificationPublisher publisher,
    IFileStorage storage,
    IClassroomNotifier classroomNotifier,
    TimeProvider timeProvider,
    ILogger<EgressResultApplier> logger)
{
    public const string NoVideoReason = "Egress ended without recording any video.";

    /// <summary>Returns whether the recording changed. Finished recordings never change.</summary>
    public async Task<bool> ApplyAsync(
        SessionRecording recording,
        LiveKitEgressEvent egress,
        CancellationToken cancellationToken)
    {
        if (recording.IsFinished)
        {
            return false;
        }

        if (egress.HasEnded)
        {
            await ApplyEndAsync(recording, egress, cancellationToken);
            return true;
        }

        var changed = false;

        if (egress.StartedAt is { } startedAt && startedAt != recording.StartedAt)
        {
            recording.CorrectStartTime(startedAt);
            changed = true;
        }

        if (egress.Status == EgressState.Ending && recording.Status == RecordingStatus.Recording)
        {
            recording.MarkProcessing();
            changed = true;
        }

        return changed;
    }

    /// <summary>Fails an open recording, for the sweep when no result arrives (research R4).</summary>
    public void Fail(SessionRecording recording, string reason)
    {
        recording.Fail(reason, timeProvider.GetUtcNow());
        RecordingLog.RecordingFailed(logger, recording.Id, recording.CourseSessionId);
    }

    /// <summary>
    /// After the save: tells the classroom when the recording stopped being in progress (research R13).
    /// Best effort.
    /// </summary>
    public async Task NotifyStateAsync(
        SessionRecording recording,
        RecordingStatus statusBefore,
        CancellationToken cancellationToken)
    {
        var wasRecording = statusBefore == RecordingStatus.Recording;
        var isRecording = recording.Status == RecordingStatus.Recording;
        if (wasRecording == isRecording)
        {
            return;
        }

        var session = await recordings.GetSessionInfoAsync(recording.CourseSessionId, cancellationToken);
        if (session?.ClassroomId is not { } classroomId)
        {
            return;
        }

        try
        {
            await classroomNotifier.RecordingStateChangedAsync(classroomId, isRecording, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            RecordingLog.RecordingStateNotSent(logger, exception, classroomId);
        }
    }

    private async Task ApplyEndAsync(
        SessionRecording recording,
        LiveKitEgressEvent egress,
        CancellationToken cancellationToken)
    {
        var endedAt = egress.EndedAt ?? timeProvider.GetUtcNow();
        var hasVideo = egress.SegmentCount > 0 || egress.Status == EgressState.Complete;
        var playlistKey = hasVideo ? PlaylistKey(recording.StorageKeyPrefix, egress.PlaylistName) : null;

        if (egress.Status is not (EgressState.Complete or EgressState.LimitReached) || playlistKey is null)
        {
            recording.Fail(
                egress.Status is EgressState.Complete or EgressState.LimitReached
                    ? NoVideoReason
                    : egress.Error ?? $"Egress ended as {egress.Status}.",
                endedAt);
            RecordingLog.RecordingFailed(logger, recording.Id, recording.CourseSessionId);
            return;
        }

        if (egress.StartedAt is { } egressStart && egressStart <= endedAt)
        {
            recording.CorrectStartTime(egressStart);
        }

        if (endedAt < recording.StartedAt)
        {
            endedAt = recording.StartedAt;
        }

        var durationSeconds = (int)Math.Round((egress.DurationNanoseconds ?? 0) / 1_000_000_000d, MidpointRounding.AwayFromZero);
        recording.Complete(playlistKey, Math.Max(0, durationSeconds), Math.Max(0, egress.SizeBytes ?? 0), endedAt);

        // The first frame's wall-clock time is the most precise chat time base (research R9).
        var firstFrame = await ReadFirstFrameTimeAsync(recording, playlistKey, cancellationToken);
        if (firstFrame is { } value && value <= endedAt)
        {
            recording.CorrectStartTime(value);
        }

        await PublishAvailableAsync(recording, cancellationToken);
        RecordingLog.RecordingReady(logger, recording.Id, recording.CourseSessionId, recording.DurationSeconds ?? 0);
    }

    private async Task<DateTimeOffset?> ReadFirstFrameTimeAsync(
        SessionRecording recording,
        string playlistKey,
        CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = await storage.OpenReadAsync(playlistKey, cancellationToken);
            using var reader = new StreamReader(stream);
            return HlsPlaylist.FirstProgramDateTime(reader);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            RecordingLog.PlaylistNotRead(logger, exception, recording.Id);
            return null;
        }
    }

    private async Task PublishAvailableAsync(SessionRecording recording, CancellationToken cancellationToken)
    {
        var context = await recordings.GetContextAsync(recording.Id, cancellationToken);
        if (context is null)
        {
            return;
        }

        var course = await courses.GetByIdAsync(context.CourseId, cancellationToken);
        if (course is null)
        {
            return;
        }

        var students = await enrollments.GetActiveStudentIdsAsync(course.Id, cancellationToken);
        var recipients = students.Append(course.TeacherId).Distinct().ToList();

        await publisher.PublishAsync(
            new NotificationRequest(
                NotificationType.RecordingAvailable,
                recipients,
                new RecordingAvailablePayload(
                    course.Id,
                    course.Title,
                    context.SessionId,
                    context.SessionTitle,
                    recording.Id)),
            cancellationToken);
    }

    /// <summary>
    /// The playlist's key in the bucket. Egress reports it as a key, a file name or a location URL; only a
    /// key under the recording's prefix is accepted.
    /// </summary>
    public static string? PlaylistKey(string prefix, string? playlistName)
    {
        if (string.IsNullOrWhiteSpace(playlistName))
        {
            return null;
        }

        var name = playlistName.Trim();
        var at = name.IndexOf(prefix, StringComparison.Ordinal);
        if (at >= 0)
        {
            var key = name[at..];
            return key.Length > prefix.Length && !key.Contains("..", StringComparison.Ordinal) ? key : null;
        }

        return name.Contains('/', StringComparison.Ordinal) || name.Contains("..", StringComparison.Ordinal)
            ? null
            : prefix + name;
    }
}

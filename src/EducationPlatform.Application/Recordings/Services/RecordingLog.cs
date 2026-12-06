using Microsoft.Extensions.Logging;

namespace EducationPlatform.Application.Recordings.Services;

/// <summary>
/// The recording log events of research R16. IDs only: no URLs, tokens, keys, webhook bodies or names.
/// </summary>
public static partial class RecordingLog
{
    [LoggerMessage(
        EventId = 13001,
        EventName = "RecordingStarted",
        Level = LogLevel.Information,
        Message = "Recording {RecordingId} of session {SessionId} in course {CourseId} started.")]
    public static partial void RecordingStarted(ILogger logger, Guid recordingId, Guid sessionId, Guid courseId);

    [LoggerMessage(
        EventId = 13002,
        EventName = "RecordingStartFailed",
        Level = LogLevel.Error,
        Message = "Recording {RecordingId} of session {SessionId} in course {CourseId} could not start; the session goes on without it.")]
    public static partial void RecordingStartFailed(
        ILogger logger,
        Exception exception,
        Guid recordingId,
        Guid sessionId,
        Guid courseId);

    [LoggerMessage(
        EventId = 13003,
        EventName = "RecordingReady",
        Level = LogLevel.Information,
        Message = "Recording {RecordingId} of session {SessionId} is ready ({DurationSeconds} s).")]
    public static partial void RecordingReady(ILogger logger, Guid recordingId, Guid sessionId, int durationSeconds);

    [LoggerMessage(
        EventId = 13004,
        EventName = "RecordingFailed",
        Level = LogLevel.Error,
        Message = "Recording {RecordingId} of session {SessionId} failed.")]
    public static partial void RecordingFailed(ILogger logger, Guid recordingId, Guid sessionId);

    [LoggerMessage(
        EventId = 13005,
        EventName = "RecordingDeleted",
        Level = LogLevel.Information,
        Message = "Recording {RecordingId} of session {SessionId} in course {CourseId} was deleted by {UserId}.")]
    public static partial void RecordingDeleted(ILogger logger, Guid recordingId, Guid sessionId, Guid courseId, Guid userId);

    [LoggerMessage(
        EventId = 13006,
        Level = LogLevel.Debug,
        Message = "Ignored an event for an egress the API doesn't know.")]
    public static partial void UnknownEgress(ILogger logger);

    [LoggerMessage(
        EventId = 13007,
        Level = LogLevel.Warning,
        Message = "Could not tell classroom {ClassroomId} that recording changed.")]
    public static partial void RecordingStateNotSent(ILogger logger, Exception exception, Guid classroomId);

    [LoggerMessage(
        EventId = 13008,
        Level = LogLevel.Warning,
        Message = "Could not read the playlist of recording {RecordingId}; the egress start time is kept.")]
    public static partial void PlaylistNotRead(ILogger logger, Exception exception, Guid recordingId);

    [LoggerMessage(
        EventId = 13009,
        Level = LogLevel.Warning,
        Message = "Could not stop the egress of recording {RecordingId}.")]
    public static partial void StopFailed(ILogger logger, Exception exception, Guid recordingId);
}

using EducationPlatform.Application.Recordings.Models;
using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Recordings.Interfaces;

/// <summary>Session recordings (spec 013 data-model.md).</summary>
public interface ISessionRecordingRepository
{
    Task AddAsync(SessionRecording recording, CancellationToken cancellationToken = default);

    /// <summary>Tracked. Deleted ones included; callers check the status.</summary>
    Task<SessionRecording?> GetByIdAsync(Guid recordingId, CancellationToken cancellationToken = default);

    /// <summary>Tracked. For webhook events.</summary>
    Task<SessionRecording?> GetByEgressIdAsync(string egressId, CancellationToken cancellationToken = default);

    /// <summary>Tracked. The session's newest recording that isn't Deleted.</summary>
    Task<SessionRecording?> GetBySessionIdAsync(Guid sessionId, CancellationToken cancellationToken = default);

    /// <summary>Not tracked. The recording with its session and course IDs and session title.</summary>
    Task<RecordingContext?> GetContextAsync(Guid recordingId, CancellationToken cancellationToken = default);

    /// <summary>The course's recordings, newest first, without Deleted ones.</summary>
    Task<IReadOnlyList<RecordingListItem>> ListByCourseAsync(Guid courseId, CancellationToken cancellationToken = default);

    /// <summary>Tracked. Recording and Processing recordings, oldest first, for the sweep (research R4).</summary>
    Task<IReadOnlyList<SessionRecording>> GetOpenAsync(int limit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Not tracked, read fresh: the session's course, status and classroom. Null when the session is missing.
    /// The start job checks it again after the egress starts (research R1).
    /// </summary>
    Task<RecordingSessionInfo?> GetSessionInfoAsync(Guid sessionId, CancellationToken cancellationToken = default);

    /// <summary>Whether the session has a recording in progress (research R13).</summary>
    Task<bool> IsRecordingAsync(Guid sessionId, CancellationToken cancellationToken = default);
}

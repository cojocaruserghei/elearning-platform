using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Domain.Entities;

/// <summary>
/// The recording of one course session (spec 013). Egress writes HLS files under
/// <see cref="StorageKeyPrefix"/>; this row tracks the egress and what the player needs.
/// </summary>
public sealed class SessionRecording
{
    public const int MaxEgressIdLength = 64;
    public const int MaxStorageKeyPrefixLength = 200;
    public const int MaxPlaylistKeyLength = 300;
    public const int MaxFailureReasonLength = 500;

    private const string DefaultFailureReason = "The recording failed.";

    private SessionRecording()
    {
    }

    public Guid Id { get; private set; }

    public Guid CourseSessionId { get; private set; }

    /// <summary>LiveKit's egress ID. Null only when the start failed before LiveKit returned one.</summary>
    public string? EgressId { get; private set; }

    public RecordingStatus Status { get; private set; }

    /// <summary><c>recordings/{courseId}/{sessionId}/{recordingId}/</c>; every file of the recording is under it.</summary>
    public string StorageKeyPrefix { get; private set; } = string.Empty;

    /// <summary>The HLS playlist's key, set when Ready. Starts with <see cref="StorageKeyPrefix"/>.</summary>
    public string? PlaylistKey { get; private set; }

    public int? DurationSeconds { get; private set; }

    public long? SizeBytes { get; private set; }

    /// <summary>When the video starts. The chat replay measures its offsets from it (research R9).</summary>
    public DateTimeOffset StartedAt { get; private set; }

    public DateTimeOffset? EndedAt { get; private set; }

    /// <summary>Why it failed, for operators. Never shown to students.</summary>
    public string? FailureReason { get; private set; }

    public DateTimeOffset? DeletedAt { get; private set; }

    /// <summary>Ready, Failed and Deleted recordings no longer change with egress events.</summary>
    public bool IsFinished => Status is RecordingStatus.Ready or RecordingStatus.Failed or RecordingStatus.Deleted;

    public static SessionRecording Start(
        Guid courseSessionId,
        Guid recordingId,
        string storageKeyPrefix,
        string egressId,
        DateTimeOffset startedAt)
    {
        RequireId(courseSessionId, nameof(courseSessionId));
        RequireId(recordingId, nameof(recordingId));
        var prefix = RequirePrefix(storageKeyPrefix);

        ArgumentException.ThrowIfNullOrWhiteSpace(egressId);
        if (egressId.Length > MaxEgressIdLength)
        {
            throw new ArgumentException(
                $"The egress ID must be at most {MaxEgressIdLength} characters.",
                nameof(egressId));
        }

        return new SessionRecording
        {
            Id = recordingId,
            CourseSessionId = courseSessionId,
            EgressId = egressId,
            Status = RecordingStatus.Recording,
            StorageKeyPrefix = prefix,
            StartedAt = startedAt
        };
    }

    /// <summary>A recording that could not start. The session goes on without it (FR-001).</summary>
    public static SessionRecording StartFailed(
        Guid courseSessionId,
        Guid recordingId,
        string storageKeyPrefix,
        string? reason,
        DateTimeOffset at)
    {
        RequireId(courseSessionId, nameof(courseSessionId));
        RequireId(recordingId, nameof(recordingId));
        var prefix = RequirePrefix(storageKeyPrefix);

        return new SessionRecording
        {
            Id = recordingId,
            CourseSessionId = courseSessionId,
            Status = RecordingStatus.Failed,
            StorageKeyPrefix = prefix,
            StartedAt = at,
            EndedAt = at,
            FailureReason = CutReason(reason)
        };
    }

    /// <summary>Moves the start to when the video really starts (egress start, then the playlist).</summary>
    public void CorrectStartTime(DateTimeOffset startedAt)
    {
        if (Status is not (RecordingStatus.Recording or RecordingStatus.Processing or RecordingStatus.Ready))
        {
            throw new InvalidOperationException("Only a recording that is not failed or deleted can move its start.");
        }

        if (EndedAt is { } endedAt && startedAt > endedAt)
        {
            throw new ArgumentOutOfRangeException(nameof(startedAt), "The start can't be after the end.");
        }

        StartedAt = startedAt;
    }

    public void MarkProcessing()
    {
        if (Status == RecordingStatus.Processing)
        {
            return;
        }

        if (Status != RecordingStatus.Recording)
        {
            throw new InvalidOperationException("Only a recording in progress can start processing.");
        }

        Status = RecordingStatus.Processing;
    }

    public void Complete(string playlistKey, int durationSeconds, long sizeBytes, DateTimeOffset endedAt)
    {
        EnsureOpen();

        ArgumentException.ThrowIfNullOrWhiteSpace(playlistKey);
        if (playlistKey.Length > MaxPlaylistKeyLength)
        {
            throw new ArgumentException(
                $"The playlist key must be at most {MaxPlaylistKeyLength} characters.",
                nameof(playlistKey));
        }

        if (!playlistKey.StartsWith(StorageKeyPrefix, StringComparison.Ordinal))
        {
            throw new ArgumentException("The playlist must be under the recording's prefix.", nameof(playlistKey));
        }

        ArgumentOutOfRangeException.ThrowIfNegative(durationSeconds);
        ArgumentOutOfRangeException.ThrowIfNegative(sizeBytes);

        if (endedAt < StartedAt)
        {
            throw new ArgumentOutOfRangeException(nameof(endedAt), "The end can't be before the start.");
        }

        Status = RecordingStatus.Ready;
        PlaylistKey = playlistKey;
        DurationSeconds = durationSeconds;
        SizeBytes = sizeBytes;
        EndedAt = endedAt;
        FailureReason = null;
    }

    public void Fail(string? reason, DateTimeOffset endedAt)
    {
        EnsureOpen();

        Status = RecordingStatus.Failed;
        EndedAt = endedAt < StartedAt ? StartedAt : endedAt;
        FailureReason = CutReason(reason);
    }

    /// <summary>
    /// Admin deletion (US3). Only Ready and Failed recordings; handlers check first and return
    /// <c>RecordingInProgress</c>.
    /// </summary>
    public void Delete(DateTimeOffset at)
    {
        if (Status is not (RecordingStatus.Ready or RecordingStatus.Failed))
        {
            throw new InvalidOperationException("Only a ready or failed recording can be deleted.");
        }

        Status = RecordingStatus.Deleted;
        DeletedAt = at;
    }

    private void EnsureOpen()
    {
        if (Status is not (RecordingStatus.Recording or RecordingStatus.Processing))
        {
            throw new InvalidOperationException("The recording has already finished.");
        }
    }

    private static string CutReason(string? reason)
    {
        var trimmed = reason?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return DefaultFailureReason;
        }

        return trimmed.Length <= MaxFailureReasonLength ? trimmed : trimmed[..MaxFailureReasonLength];
    }

    private static string RequirePrefix(string storageKeyPrefix)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(storageKeyPrefix);
        if (storageKeyPrefix.Length > MaxStorageKeyPrefixLength)
        {
            throw new ArgumentException(
                $"The storage key prefix must be at most {MaxStorageKeyPrefixLength} characters.",
                nameof(storageKeyPrefix));
        }

        if (!storageKeyPrefix.EndsWith('/'))
        {
            throw new ArgumentException("The storage key prefix must end with '/'.", nameof(storageKeyPrefix));
        }

        return storageKeyPrefix;
    }

    private static void RequireId(Guid value, string name)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("The ID is required.", name);
        }
    }
}

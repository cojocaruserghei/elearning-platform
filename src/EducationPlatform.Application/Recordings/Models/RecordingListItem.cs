using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Recordings.Models;

/// <summary>One row of a course's recordings list (contracts/recordings-api.md).</summary>
public sealed record RecordingListItem(
    Guid Id,
    Guid SessionId,
    string SessionTitle,
    RecordingStatus Status,
    DateTimeOffset StartedAt,
    DateTimeOffset? EndedAt,
    int? DurationSeconds);

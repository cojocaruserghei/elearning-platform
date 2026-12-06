using EducationPlatform.Application.Recordings.Models;

namespace EducationPlatform.Api.Endpoints.Recordings.DTO;

/// <summary>contracts/recordings-api.md. No failure reason, egress ID or storage key is ever returned.</summary>
public sealed record RecordingItemResponse(
    Guid Id,
    Guid SessionId,
    string SessionTitle,
    string Status,
    DateTimeOffset StartedAt,
    DateTimeOffset? EndedAt,
    int? DurationSeconds)
{
    public static RecordingItemResponse From(RecordingListItem item) =>
        new(
            item.Id,
            item.SessionId,
            item.SessionTitle,
            item.Status.ToString(),
            item.StartedAt,
            item.EndedAt,
            item.DurationSeconds);
}

public sealed record CourseRecordingsResponse(IReadOnlyList<RecordingItemResponse> Recordings);

public sealed record RecordingResponse(
    Guid Id,
    Guid SessionId,
    string SessionTitle,
    string Status,
    DateTimeOffset StartedAt,
    DateTimeOffset? EndedAt,
    int? DurationSeconds,
    Guid CourseId,
    string CourseTitle);

public sealed record RecordingPlaybackResponse(string PlaylistUrl, DateTimeOffset ExpiresAt, DateTimeOffset StartedAt);

public sealed record RecordingChatMessageResponse(
    Guid Id,
    string SenderDisplayName,
    string Content,
    DateTimeOffset SentAt,
    long OffsetMs);

public sealed record RecordingChatResponse(DateTimeOffset StartedAt, IReadOnlyList<RecordingChatMessageResponse> Messages);

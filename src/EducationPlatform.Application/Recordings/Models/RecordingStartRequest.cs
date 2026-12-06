namespace EducationPlatform.Application.Recordings.Models;

/// <summary>What the recorder needs to record a classroom's room into <paramref name="StorageKeyPrefix"/>.</summary>
public sealed record RecordingStartRequest(Guid RecordingId, Guid ClassroomId, string StorageKeyPrefix);

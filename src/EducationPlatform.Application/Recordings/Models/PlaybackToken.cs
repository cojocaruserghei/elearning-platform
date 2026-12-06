namespace EducationPlatform.Application.Recordings.Models;

/// <summary>What a playback token carries (research R7): the recording, who asked, and when it expires.</summary>
public sealed record PlaybackToken(Guid RecordingId, Guid UserId, DateTimeOffset ExpiresAt);

namespace EducationPlatform.Application.Notifications.Payloads;

/// <summary>
/// <c>SessionStarted</c> (017 contracts/session-started-notification.md): in-app only. The frontend opens
/// the classroom with <see cref="ClassroomId"/>.
/// </summary>
public sealed record SessionStartedPayload(
    Guid CourseId,
    string CourseTitle,
    Guid SessionId,
    string SessionTitle,
    Guid ClassroomId)
{
    /// <summary>
    /// One per student per session. The dedup index is unique across all users, so the key names the
    /// recipient too (the contract's <c>session-started:&lt;sessionId&gt;</c> plus the user).
    /// </summary>
    public static string DedupKey(Guid sessionId, Guid userId) => $"session-started:{sessionId}:{userId}";
}

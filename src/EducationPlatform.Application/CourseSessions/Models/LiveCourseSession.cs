namespace EducationPlatform.Application.CourseSessions.Models;

/// <summary>
/// A session that is live right now, for the Admin's Live classes page (016 data-model.md LiveCourseSession).
/// </summary>
/// <param name="TeacherDisplayName">Null when the teacher has no display name.</param>
/// <param name="StartedAt">When the session went live: its classroom's creation time (research R2).</param>
public sealed record LiveCourseSession(
    Guid SessionId,
    Guid CourseId,
    string CourseTitle,
    string SessionTitle,
    Guid TeacherId,
    string? TeacherDisplayName,
    DateTimeOffset ScheduledStartsAt,
    DateTimeOffset ScheduledEndsAt,
    DateTimeOffset StartedAt,
    Guid LiveClassroomId);

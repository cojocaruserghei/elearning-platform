using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.CourseSessions.Models;

/// <summary>
/// One session on the caller's Live Now page (018 data-model.md LiveNowSession): live, or starting in the next
/// seven days.
/// </summary>
/// <param name="Status">Live or Scheduled only.</param>
/// <param name="StartedAt">When the classroom opened; set for live items, null for upcoming ones.</param>
/// <param name="LiveClassroomId">The open classroom; set for live items, null for upcoming ones.</param>
/// <param name="IsTeaching">The caller teaches the session's course.</param>
public sealed record LiveNowSession(
    Guid SessionId,
    Guid CourseId,
    string CourseTitle,
    string SessionTitle,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    CourseSessionStatus Status,
    DateTimeOffset? StartedAt,
    Guid? LiveClassroomId,
    bool IsTeaching);

using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.CourseSessions.DTO;

/// <summary>
/// A session with what "my sessions" shows next to it (003 FR-010, FR-013).
/// <see cref="TeacherId"/> is the course's teacher (010 research R2).
/// <see cref="LiveClassroomId"/> is set only while the session is Live.
/// </summary>
public sealed record CourseSessionWithCourse(
    CourseSession Session,
    string CourseTitle,
    Guid TeacherId,
    string TeacherDisplayName,
    Guid? LiveClassroomId);

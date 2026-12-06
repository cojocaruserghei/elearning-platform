using EducationPlatform.Application.CourseSessions.DTO;

namespace EducationPlatform.Application.CourseSessions.UseCases.Queries.GetMyCourseSessions;

/// <summary>
/// One of the caller's sessions. <see cref="IsTeaching"/> is true when the caller teaches the session's course
/// (010 research R2).
/// </summary>
public sealed record MyCourseSession(
    CourseSessionWithCourse Item,
    bool IsTeaching);

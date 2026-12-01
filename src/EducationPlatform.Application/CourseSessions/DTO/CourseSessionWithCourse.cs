using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.CourseSessions.DTO;

public sealed record CourseSessionWithCourse(
    CourseSession Session,
    string CourseTitle);

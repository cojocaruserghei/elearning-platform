using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Enrollments.DTO;

/// <summary>A student's enrollment in one of the teacher's courses (018 FR-013).</summary>
public sealed record TeacherStudentCourse(
    Guid CourseId,
    string CourseTitle,
    CourseStatus CourseStatus,
    EnrollmentStatus EnrollmentStatus,
    DateTimeOffset EnrolledAt,
    DateTimeOffset? WithdrawnAt,
    bool WasRemoved);

using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Enrollments.DTO;

public sealed record EnrollmentWithCourse(
    Enrollment Enrollment,
    string CourseTitle,
    string? CourseDescription);

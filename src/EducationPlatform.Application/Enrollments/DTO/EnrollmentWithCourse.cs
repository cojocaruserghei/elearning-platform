using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Enrollments.DTO;

public sealed record EnrollmentWithCourse(
    Enrollment Enrollment,
    string CourseTitle,
    string? CourseDescription,
    CourseStatus CourseStatus);

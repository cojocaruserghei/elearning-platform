using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Enrollments.DTO;

/// <summary>A course of the teacher's that has at least one enrollment, for the course filter (018 R6).</summary>
public sealed record TeacherCourseOption(
    Guid CourseId,
    string Title,
    CourseStatus Status);

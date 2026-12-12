using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.AdminDashboard.Models;

/// <summary>A course in the "Top 5 courses" list (FR-008).</summary>
public sealed record TopCourseRow(
    Guid CourseId,
    string Title,
    CourseStatus Status,
    string TeacherDisplayName,
    int EnrolledStudents);

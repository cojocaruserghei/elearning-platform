using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Courses.Models;

/// <summary>A course in the courses list, with its teacher's display name (016 FR-004).</summary>
/// <param name="Course">The course.</param>
/// <param name="TeacherDisplayName">Null when the teacher has no display name or no longer exists.</param>
/// <param name="TeacherIsActive">
/// Whether the teacher's account is active; false when the teacher no longer exists. The handler clears it to null
/// for everyone but Admins (027 data-model.md).
/// </param>
public sealed record CourseListItem(
    Course Course,
    string? TeacherDisplayName,
    bool? TeacherIsActive = null);

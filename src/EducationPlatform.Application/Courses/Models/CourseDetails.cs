using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Courses.Models;

/// <summary>
/// A course with its teacher's name (027 data-model.md). <paramref name="TeacherIsActive"/> is filled for Admins
/// only and is null for everyone else; a teacher who can't be found counts as inactive.
/// </summary>
public sealed record CourseDetails(
    Course Course,
    string? TeacherDisplayName,
    bool? TeacherIsActive);

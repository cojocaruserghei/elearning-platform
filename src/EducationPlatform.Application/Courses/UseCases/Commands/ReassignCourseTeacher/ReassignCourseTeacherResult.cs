using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Courses.UseCases.Commands.ReassignCourseTeacher;

/// <summary><paramref name="TeacherDisplayName"/> is the new teacher's name, null when they have none.</summary>
public sealed record ReassignCourseTeacherResult(
    Course? Course,
    ReassignCourseTeacherError? Error,
    string? TeacherDisplayName = null)
{
    public bool Succeeded => Course is not null;

    public static ReassignCourseTeacherResult Success(Course course, string? teacherDisplayName) =>
        new(course, null, teacherDisplayName);

    public static ReassignCourseTeacherResult Failure(ReassignCourseTeacherError error) =>
        new(null, error);
}

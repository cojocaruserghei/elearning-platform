using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Courses.UseCases.Commands.ReassignCourseTeacher;

public sealed record ReassignCourseTeacherResult(
    Course? Course,
    ReassignCourseTeacherError? Error)
{
    public bool Succeeded => Course is not null;

    public static ReassignCourseTeacherResult Success(Course course) =>
        new(course, null);

    public static ReassignCourseTeacherResult Failure(ReassignCourseTeacherError error) =>
        new(null, error);
}

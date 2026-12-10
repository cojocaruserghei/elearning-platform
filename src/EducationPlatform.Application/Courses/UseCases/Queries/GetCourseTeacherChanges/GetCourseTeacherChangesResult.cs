using EducationPlatform.Application.Courses.Models;

namespace EducationPlatform.Application.Courses.UseCases.Queries.GetCourseTeacherChanges;

public sealed record GetCourseTeacherChangesResult(
    IReadOnlyList<CourseTeacherChangeItem>? Items,
    GetCourseTeacherChangesError? Error)
{
    public bool Succeeded => Items is not null;

    public static GetCourseTeacherChangesResult Success(IReadOnlyList<CourseTeacherChangeItem> items) =>
        new(items, null);

    public static GetCourseTeacherChangesResult Failure(GetCourseTeacherChangesError error) => new(null, error);
}

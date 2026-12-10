using EducationPlatform.Application.Courses.Models;

namespace EducationPlatform.Application.Courses.UseCases.Queries.GetCourseTeacherClashes;

public sealed record GetCourseTeacherClashesResult(
    IReadOnlyList<TeacherClash>? Items,
    GetCourseTeacherClashesError? Error)
{
    public bool Succeeded => Items is not null;

    public static GetCourseTeacherClashesResult Success(IReadOnlyList<TeacherClash> items) => new(items, null);

    public static GetCourseTeacherClashesResult Failure(GetCourseTeacherClashesError error) => new(null, error);
}

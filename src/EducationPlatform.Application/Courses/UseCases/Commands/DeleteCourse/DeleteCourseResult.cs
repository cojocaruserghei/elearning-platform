namespace EducationPlatform.Application.Courses.UseCases.Commands.DeleteCourse;

public sealed record DeleteCourseResult(
    bool Succeeded,
    DeleteCourseError? Error)
{
    public static DeleteCourseResult Success() =>
        new(true, null);

    public static DeleteCourseResult Failure(DeleteCourseError error) =>
        new(false, error);
}

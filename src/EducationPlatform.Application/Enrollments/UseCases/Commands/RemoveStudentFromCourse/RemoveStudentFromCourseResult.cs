namespace EducationPlatform.Application.Enrollments.UseCases.Commands.RemoveStudentFromCourse;

public sealed record RemoveStudentFromCourseResult(RemoveStudentFromCourseError? Error)
{
    public bool Succeeded => Error is null;

    public static RemoveStudentFromCourseResult Success() => new((RemoveStudentFromCourseError?)null);

    public static RemoveStudentFromCourseResult Failure(RemoveStudentFromCourseError error) => new(error);
}

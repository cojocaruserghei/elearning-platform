namespace EducationPlatform.Application.Courses.Covers.UseCases.Commands.RemoveCourseCover;

public sealed record RemoveCourseCoverResult(bool Succeeded, RemoveCourseCoverError? Error)
{
    public static RemoveCourseCoverResult Success() => new(true, null);

    public static RemoveCourseCoverResult Failure(RemoveCourseCoverError error) => new(false, error);
}

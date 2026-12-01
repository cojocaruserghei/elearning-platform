namespace EducationPlatform.Application.CourseSessions.UseCases.Commands.UpdateCourseSessionDetails;

public sealed record UpdateCourseSessionDetailsResult(
    bool Succeeded,
    UpdateCourseSessionDetailsError? Error)
{
    public static UpdateCourseSessionDetailsResult Success() =>
        new(true, null);

    public static UpdateCourseSessionDetailsResult Failure(
        UpdateCourseSessionDetailsError error) =>
        new(false, error);
}

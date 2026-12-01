namespace EducationPlatform.Application.CourseSessions.UseCases.Commands.StartCourseSession;

public sealed record StartCourseSessionResult(
    bool Succeeded,
    StartCourseSessionError? Error)
{
    public static StartCourseSessionResult Success() =>
        new(true, null);

    public static StartCourseSessionResult Failure(
        StartCourseSessionError error) =>
        new(false, error);
}

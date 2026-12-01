namespace EducationPlatform.Application.CourseSessions.UseCases.Commands.CompleteCourseSession;

public sealed record CompleteCourseSessionResult(
    bool Succeeded,
    CompleteCourseSessionError? Error)
{
    public static CompleteCourseSessionResult Success() =>
        new(true, null);

    public static CompleteCourseSessionResult Failure(
        CompleteCourseSessionError error) =>
        new(false, error);
}

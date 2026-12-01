namespace EducationPlatform.Application.CourseSessions.UseCases.Commands.RescheduleCourseSession;

public sealed record RescheduleCourseSessionResult(
    bool Succeeded,
    RescheduleCourseSessionError? Error)
{
    public static RescheduleCourseSessionResult Success() =>
        new(true, null);

    public static RescheduleCourseSessionResult Failure(
        RescheduleCourseSessionError error) =>
        new(false, error);
}

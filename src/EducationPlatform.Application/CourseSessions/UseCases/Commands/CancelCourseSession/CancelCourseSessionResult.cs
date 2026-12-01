namespace EducationPlatform.Application.CourseSessions.UseCases.Commands.CancelCourseSession;

public sealed record CancelCourseSessionResult(
    bool Succeeded,
    CancelCourseSessionError? Error)
{
    public static CancelCourseSessionResult Success() =>
        new(true, null);

    public static CancelCourseSessionResult Failure(
        CancelCourseSessionError error) =>
        new(false, error);
}

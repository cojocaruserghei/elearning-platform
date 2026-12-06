namespace EducationPlatform.Application.CourseSessions.UseCases.Queries.GetMyCourseSessions;

public sealed record GetMyCourseSessionsResult(
    bool Succeeded,
    GetMyCourseSessionsError? Error,
    IReadOnlyList<MyCourseSession> Sessions)
{
    public static GetMyCourseSessionsResult Success(
        IReadOnlyList<MyCourseSession> sessions)
        => new(true, null, sessions);

    public static GetMyCourseSessionsResult Failure(
        GetMyCourseSessionsError error)
        => new(false, error, []);
}

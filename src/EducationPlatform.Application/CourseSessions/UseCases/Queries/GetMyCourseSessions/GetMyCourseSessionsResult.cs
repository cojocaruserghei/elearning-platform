using EducationPlatform.Application.CourseSessions.DTO;

namespace EducationPlatform.Application.CourseSessions.UseCases.Queries.GetMyCourseSessions;

public sealed record GetMyCourseSessionsResult(
    bool IsSuccess,
    GetMyCourseSessionsError? Error,
    IReadOnlyList<CourseSessionWithCourse> Sessions)
{
    public static GetMyCourseSessionsResult Success(
        IReadOnlyList<CourseSessionWithCourse> sessions)
        => new(true, null, sessions);

    public static GetMyCourseSessionsResult Failure(
        GetMyCourseSessionsError error)
        => new(false, error, []);
}

using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.CourseSessions.UseCases.Queries.GetCourseSessions;

public sealed record GetCourseSessionsResult(
    IReadOnlyList<CourseSession>? Sessions,
    GetCourseSessionsError? Error)
{
    public bool Succeeded => Sessions is not null;

    public static GetCourseSessionsResult Success(
        IReadOnlyList<CourseSession> sessions) =>
        new(sessions, null);

    public static GetCourseSessionsResult Failure(
        GetCourseSessionsError error) =>
        new(null, error);
}

using EducationPlatform.Application.CourseSessions.Models;

namespace EducationPlatform.Application.CourseSessions.UseCases.Queries.GetLiveCourseSessions;

public sealed record GetLiveCourseSessionsResult(
    bool Succeeded,
    GetLiveCourseSessionsError? Error,
    IReadOnlyList<LiveCourseSession> Items,
    int TotalCount,
    int Page,
    int PageSize)
{
    public int TotalPages =>
        PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;

    public static GetLiveCourseSessionsResult Success(
        IReadOnlyList<LiveCourseSession> items,
        int totalCount,
        int page,
        int pageSize)
        => new(true, null, items, totalCount, page, pageSize);

    public static GetLiveCourseSessionsResult Failure(
        GetLiveCourseSessionsError error)
        => new(false, error, [], 0, 0, 0);
}

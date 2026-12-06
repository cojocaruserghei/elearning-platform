using MediatR;

namespace EducationPlatform.Application.CourseSessions.UseCases.Queries.GetLiveCourseSessions;

/// <summary>Every session that is live right now, for Admins (016 contracts/live-sessions-api.md).</summary>
public sealed record GetLiveCourseSessionsQuery(
    int Page = 1,
    int PageSize = GetLiveCourseSessionsQuery.DefaultPageSize)
    : IRequest<GetLiveCourseSessionsResult>
{
    public const int DefaultPageSize = 20;

    public const int MaxPageSize = 50;
}

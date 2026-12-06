using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseSessions.Interfaces;
using MediatR;

namespace EducationPlatform.Application.CourseSessions.UseCases.Queries.GetLiveCourseSessions;

/// <summary>
/// Every Live session with an Open classroom, oldest start first (016 research R1). Admins only.
/// </summary>
public sealed class GetLiveCourseSessionsQueryHandler(
    ICurrentUser currentUser,
    ICourseSessionRepository courseSessionRepository)
    : IRequestHandler<GetLiveCourseSessionsQuery, GetLiveCourseSessionsResult>
{
    public async Task<GetLiveCourseSessionsResult> Handle(
        GetLiveCourseSessionsQuery request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null || !currentUser.IsInRole("Admin"))
        {
            return GetLiveCourseSessionsResult.Failure(
                GetLiveCourseSessionsError.Forbidden);
        }

        var (items, totalCount) = await courseSessionRepository.GetLivePageAsync(
            request.Page,
            request.PageSize,
            cancellationToken);

        return GetLiveCourseSessionsResult.Success(
            items,
            totalCount,
            request.Page,
            request.PageSize);
    }
}

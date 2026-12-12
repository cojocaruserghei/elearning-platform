using EducationPlatform.Application.AdminDashboard.Interfaces;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Identity;
using MediatR;

namespace EducationPlatform.Application.AdminDashboard.UseCases.Queries.GetCourseEnrollmentStats;

public sealed class GetCourseEnrollmentStatsQueryHandler(
    ICurrentUser currentUser,
    IAdminDashboardReadRepository dashboard,
    TimeProvider timeProvider)
    : IRequestHandler<GetCourseEnrollmentStatsQuery, GetCourseEnrollmentStatsResult>
{
    private const int TopCourseCount = 5;

    public async Task<GetCourseEnrollmentStatsResult> Handle(
        GetCourseEnrollmentStatsQuery request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(IdentityRules.AdminRole))
        {
            return GetCourseEnrollmentStatsResult.Failure(GetCourseEnrollmentStatsError.Forbidden);
        }

        var generatedAt = timeProvider.GetUtcNow();
        var enrollmentCounts = await dashboard.GetActiveEnrollmentCountsAsync(cancellationToken);
        var topCourses = await dashboard.GetTopCoursesAsync(TopCourseCount, cancellationToken);

        return GetCourseEnrollmentStatsResult.Success(
            CourseSizeGroups.Assign(enrollmentCounts),
            topCourses,
            generatedAt);
    }
}

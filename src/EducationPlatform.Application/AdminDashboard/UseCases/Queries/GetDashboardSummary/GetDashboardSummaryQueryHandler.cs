using EducationPlatform.Application.AdminDashboard.Interfaces;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Identity;
using MediatR;

namespace EducationPlatform.Application.AdminDashboard.UseCases.Queries.GetDashboardSummary;

public sealed class GetDashboardSummaryQueryHandler(
    ICurrentUser currentUser,
    IAdminDashboardReadRepository dashboard,
    TimeProvider timeProvider)
    : IRequestHandler<GetDashboardSummaryQuery, GetDashboardSummaryResult>
{
    public async Task<GetDashboardSummaryResult> Handle(
        GetDashboardSummaryQuery request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(IdentityRules.AdminRole))
        {
            return GetDashboardSummaryResult.Failure(GetDashboardSummaryError.Forbidden);
        }

        var generatedAt = timeProvider.GetUtcNow();
        var counts = await dashboard.GetCountsAsync(cancellationToken);

        return GetDashboardSummaryResult.Success(counts, generatedAt);
    }
}

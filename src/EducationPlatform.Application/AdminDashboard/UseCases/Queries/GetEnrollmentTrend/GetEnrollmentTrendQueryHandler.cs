using EducationPlatform.Application.AdminDashboard.Interfaces;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Identity;
using MediatR;

namespace EducationPlatform.Application.AdminDashboard.UseCases.Queries.GetEnrollmentTrend;

/// <summary>The validator has already accepted the range and the time zone.</summary>
public sealed class GetEnrollmentTrendQueryHandler(
    ICurrentUser currentUser,
    IAdminDashboardReadRepository dashboard,
    TimeProvider timeProvider)
    : IRequestHandler<GetEnrollmentTrendQuery, GetEnrollmentTrendResult>
{
    public async Task<GetEnrollmentTrendResult> Handle(
        GetEnrollmentTrendQuery request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(IdentityRules.AdminRole))
        {
            return GetEnrollmentTrendResult.Failure(GetEnrollmentTrendError.Forbidden);
        }

        GetEnrollmentTrendInput.TryParseRange(request.Range, out var range);
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(request.TimeZone!);

        var generatedAt = timeProvider.GetUtcNow();
        var periods = TrendPeriods.Build(range, generatedAt, timeZone);
        var counts = await dashboard.GetTrendCountsAsync(
            periods.Select(period => period.StartsAt).ToArray(),
            cancellationToken);

        return GetEnrollmentTrendResult.Success(
            range,
            request.TimeZone!,
            TrendPeriods.Fill(periods, counts),
            generatedAt);
    }
}

using EducationPlatform.Application.AdminDashboard.Models;

namespace EducationPlatform.Application.AdminDashboard.UseCases.Queries.GetDashboardSummary;

public sealed record GetDashboardSummaryResult(
    bool Succeeded,
    DashboardCounts? Counts,
    DateTimeOffset GeneratedAt,
    GetDashboardSummaryError? Error)
{
    public static GetDashboardSummaryResult Success(DashboardCounts counts, DateTimeOffset generatedAt) =>
        new(true, counts, generatedAt, null);

    public static GetDashboardSummaryResult Failure(GetDashboardSummaryError error) =>
        new(false, null, default, error);
}

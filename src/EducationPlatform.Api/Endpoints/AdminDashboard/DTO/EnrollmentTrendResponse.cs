using EducationPlatform.Application.AdminDashboard.Models;
using EducationPlatform.Application.AdminDashboard.UseCases.Queries.GetEnrollmentTrend;

namespace EducationPlatform.Api.Endpoints.AdminDashboard.DTO;

/// <summary>The body of <c>GET /api/admin/dashboard/trend</c> (028 contract).</summary>
public sealed record EnrollmentTrendResponse(
    string Range,
    string TimeZone,
    IReadOnlyList<PeriodCount> Periods,
    TrendTotalsResponse Totals,
    DateTimeOffset GeneratedAt)
{
    public static EnrollmentTrendResponse From(GetEnrollmentTrendResult result) =>
        new(
            result.Range.ToString(),
            result.TimeZone!,
            result.Periods!,
            new TrendTotalsResponse(result.TotalEnrollments, result.TotalRegistrations),
            result.GeneratedAt);
}

public sealed record TrendTotalsResponse(int Enrollments, int Registrations);

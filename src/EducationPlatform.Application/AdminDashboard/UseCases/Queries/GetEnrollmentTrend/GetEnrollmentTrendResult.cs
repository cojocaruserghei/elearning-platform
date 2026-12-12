using EducationPlatform.Application.AdminDashboard.Models;

namespace EducationPlatform.Application.AdminDashboard.UseCases.Queries.GetEnrollmentTrend;

public sealed record GetEnrollmentTrendResult(
    bool Succeeded,
    TrendRange Range,
    string? TimeZone,
    IReadOnlyList<PeriodCount>? Periods,
    DateTimeOffset GeneratedAt,
    GetEnrollmentTrendError? Error)
{
    public int TotalEnrollments => Periods?.Sum(period => period.Enrollments) ?? 0;

    public int TotalRegistrations => Periods?.Sum(period => period.Registrations) ?? 0;

    public static GetEnrollmentTrendResult Success(
        TrendRange range,
        string timeZone,
        IReadOnlyList<PeriodCount> periods,
        DateTimeOffset generatedAt) =>
        new(true, range, timeZone, periods, generatedAt, null);

    public static GetEnrollmentTrendResult Failure(GetEnrollmentTrendError error) =>
        new(false, default, null, null, default, error);
}

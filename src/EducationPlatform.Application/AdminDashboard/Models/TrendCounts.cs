namespace EducationPlatform.Application.AdminDashboard.Models;

/// <summary>
/// Counts by the period's index in the requested list. Periods without any have no entry; the handler
/// shows them as zero (research R4).
/// </summary>
public sealed record TrendCounts(
    IReadOnlyDictionary<int, int> Enrollments,
    IReadOnlyDictionary<int, int> Registrations);

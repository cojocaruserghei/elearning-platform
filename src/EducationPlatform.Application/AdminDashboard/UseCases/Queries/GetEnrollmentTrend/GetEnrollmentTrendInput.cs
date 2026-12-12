using EducationPlatform.Application.AdminDashboard.Models;

namespace EducationPlatform.Application.AdminDashboard.UseCases.Queries.GetEnrollmentTrend;

/// <summary>Reads the query's texts, the same way for the validator and the handler.</summary>
internal static class GetEnrollmentTrendInput
{
    /// <summary>By name only: <c>Enum.TryParse</c> would also accept numbers such as "7".</summary>
    public static bool TryParseRange(string? value, out TrendRange range)
    {
        range = TrendRange.Last30Days;
        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        foreach (var candidate in Enum.GetValues<TrendRange>())
        {
            if (string.Equals(candidate.ToString(), value, StringComparison.OrdinalIgnoreCase))
            {
                range = candidate;
                return true;
            }
        }

        return false;
    }

    public static bool IsTimeZone(string? value) =>
        value is not null && TimeZoneInfo.TryFindSystemTimeZoneById(value, out _);
}

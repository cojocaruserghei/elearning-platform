using EducationPlatform.Application.AdminDashboard.Models;

namespace EducationPlatform.Application.AdminDashboard;

/// <summary>
/// The periods of the trend chart (FR-010): the current day, week or month in the Admin's time zone and the
/// ones before it, oldest first. Weeks start on Monday.
/// </summary>
public static class TrendPeriods
{
    public static IReadOnlyList<TrendPeriod> Build(TrendRange range, DateTimeOffset now, TimeZoneInfo timeZone)
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, timeZone).DateTime);

        var dates = range switch
        {
            TrendRange.Last30Days => Enumerable.Range(-29, 30).Select(today.AddDays),
            TrendRange.Last12Weeks => Enumerable.Range(-11, 12).Select(week => MondayOf(today).AddDays(week * 7)),
            TrendRange.Last12Months => Enumerable.Range(-11, 12)
                .Select(new DateOnly(today.Year, today.Month, 1).AddMonths),
            _ => throw new ArgumentOutOfRangeException(nameof(range), range, "Unknown trend range.")
        };

        return dates.Select(date => new TrendPeriod(date, StartOfDay(date, timeZone))).ToArray();
    }

    /// <summary>Adds the counts to the periods; a period without any gets zero.</summary>
    public static IReadOnlyList<PeriodCount> Fill(IReadOnlyList<TrendPeriod> periods, TrendCounts counts) =>
        periods
            .Select((period, index) => new PeriodCount(
                period.Date,
                counts.Enrollments.GetValueOrDefault(index),
                counts.Registrations.GetValueOrDefault(index)))
            .ToArray();

    private static DateOnly MondayOf(DateOnly date) => date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

    /// <summary>The first instant of a local day, also when a clock change skips or repeats midnight.</summary>
    private static DateTimeOffset StartOfDay(DateOnly date, TimeZoneInfo timeZone)
    {
        var local = date.ToDateTime(TimeOnly.MinValue);

        // Clocks that jump forward at midnight: the day starts at the first time that exists.
        while (timeZone.IsInvalidTime(local))
        {
            local = local.AddMinutes(15);
        }

        // Clocks that go back over midnight: the earlier of the two midnights has the larger offset.
        var offset = timeZone.IsAmbiguousTime(local)
            ? timeZone.GetAmbiguousTimeOffsets(local).Max()
            : timeZone.GetUtcOffset(local);

        return new DateTimeOffset(local, offset).ToUniversalTime();
    }
}

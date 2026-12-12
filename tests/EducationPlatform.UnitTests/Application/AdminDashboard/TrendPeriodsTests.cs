using EducationPlatform.Application.AdminDashboard;
using EducationPlatform.Application.AdminDashboard.Models;

namespace EducationPlatform.UnitTests.Application.AdminDashboard;

/// <summary>028 FR-010: the periods follow the Admin's time zone and end with the current one.</summary>
public sealed class TrendPeriodsTests
{
    // A Friday.
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 9, 30, 0, TimeSpan.Zero);

    private static readonly TimeZoneInfo Chisinau = TimeZoneInfo.FindSystemTimeZoneById("Europe/Chisinau");

    [Fact]
    public void Build_Last30Days_EndsToday()
    {
        var periods = TrendPeriods.Build(TrendRange.Last30Days, Now, Chisinau);

        Assert.Equal(30, periods.Count);
        Assert.Equal(new DateOnly(2026, 11, 12), periods[0].Date);
        Assert.Equal(new DateOnly(2026, 12, 11), periods[^1].Date);

        // Midnight in Chisinau is 22:00 UTC the day before, in winter.
        Assert.Equal(new DateTimeOffset(2026, 12, 10, 22, 0, 0, TimeSpan.Zero), periods[^1].StartsAt);
        AssertAscending(periods);
    }

    [Fact]
    public void Build_Last12Weeks_StartsEachWeekOnMonday()
    {
        var periods = TrendPeriods.Build(TrendRange.Last12Weeks, Now, Chisinau);

        Assert.Equal(12, periods.Count);
        Assert.All(periods, period => Assert.Equal(DayOfWeek.Monday, period.Date.DayOfWeek));
        Assert.Equal(new DateOnly(2026, 12, 7), periods[^1].Date);
        Assert.Equal(new DateOnly(2026, 9, 21), periods[0].Date);

        // The clocks went back on 25 October, so the September weeks start an hour earlier in UTC.
        Assert.Equal(new DateTimeOffset(2026, 9, 20, 21, 0, 0, TimeSpan.Zero), periods[0].StartsAt);
        Assert.Equal(new DateTimeOffset(2026, 12, 6, 22, 0, 0, TimeSpan.Zero), periods[^1].StartsAt);
        AssertAscending(periods);
    }

    [Theory]
    [InlineData(2026, 12, 13, 7)]
    [InlineData(2026, 12, 14, 14)]
    public void Build_Last12Weeks_SundayBelongsToTheWeekBefore(int year, int month, int day, int monday)
    {
        var now = new DateTimeOffset(year, month, day, 12, 0, 0, TimeSpan.Zero);

        var periods = TrendPeriods.Build(TrendRange.Last12Weeks, now, TimeZoneInfo.Utc);

        Assert.Equal(new DateOnly(2026, 12, monday), periods[^1].Date);
    }

    [Fact]
    public void Build_Last12Months_StartsEachMonthOnTheFirst()
    {
        var periods = TrendPeriods.Build(TrendRange.Last12Months, Now, Chisinau);

        Assert.Equal(12, periods.Count);
        Assert.Equal(new DateOnly(2026, 1, 1), periods[0].Date);
        Assert.Equal(new DateOnly(2026, 12, 1), periods[^1].Date);
        Assert.All(periods, period => Assert.Equal(1, period.Date.Day));
        AssertAscending(periods);
    }

    [Theory]
    [InlineData("Pacific/Kiritimati", 12)]
    [InlineData("Pacific/Pago_Pago", 11)]
    public void Build_UsesTodayInTheTimeZone(string timeZone, int today)
    {
        var lateEvening = new DateTimeOffset(2026, 12, 11, 23, 30, 0, TimeSpan.Zero);

        var periods = TrendPeriods.Build(
            TrendRange.Last30Days,
            lateEvening,
            TimeZoneInfo.FindSystemTimeZoneById(timeZone));

        Assert.Equal(new DateOnly(2026, 12, today), periods[^1].Date);
    }

    // Clocks in Santiago jump from 00:00 to 01:00, so that day has no midnight.
    [Fact]
    public void Build_WhenMidnightIsSkipped_StartsTheDayAtItsFirstTime()
    {
        var santiago = TimeZoneInfo.FindSystemTimeZoneById("America/Santiago");
        var now = new DateTimeOffset(2024, 9, 10, 12, 0, 0, TimeSpan.Zero);

        var day = Assert.Single(
            TrendPeriods.Build(TrendRange.Last30Days, now, santiago),
            period => period.Date == new DateOnly(2024, 9, 8));

        Assert.Equal(new DateTimeOffset(2024, 9, 8, 4, 0, 0, TimeSpan.Zero), day.StartsAt);
    }

    // Clocks in Havana go back from 01:00 to 00:00, so that day has two midnights.
    [Fact]
    public void Build_WhenMidnightIsRepeated_StartsTheDayAtTheFirstOne()
    {
        var havana = TimeZoneInfo.FindSystemTimeZoneById("America/Havana");
        var now = new DateTimeOffset(2024, 11, 10, 12, 0, 0, TimeSpan.Zero);

        var day = Assert.Single(
            TrendPeriods.Build(TrendRange.Last30Days, now, havana),
            period => period.Date == new DateOnly(2024, 11, 3));

        Assert.Equal(new DateTimeOffset(2024, 11, 3, 4, 0, 0, TimeSpan.Zero), day.StartsAt);
    }

    [Fact]
    public void Fill_ShowsPeriodsWithoutCountsAsZero()
    {
        var periods = TrendPeriods.Build(TrendRange.Last12Months, Now, Chisinau);

        var filled = TrendPeriods.Fill(
            periods,
            new TrendCounts(
                new Dictionary<int, int> { [11] = 5, [3] = 1 },
                new Dictionary<int, int> { [11] = 3 }));

        Assert.Equal(12, filled.Count);
        Assert.Equal(new PeriodCount(new DateOnly(2026, 12, 1), 5, 3), filled[^1]);
        Assert.Equal(new PeriodCount(new DateOnly(2026, 4, 1), 1, 0), filled[3]);
        Assert.Equal(new PeriodCount(new DateOnly(2026, 1, 1), 0, 0), filled[0]);
    }

    private static void AssertAscending(IReadOnlyList<TrendPeriod> periods) =>
        Assert.Equal(periods.OrderBy(period => period.StartsAt), periods);
}

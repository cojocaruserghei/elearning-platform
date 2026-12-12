using EducationPlatform.Application.AdminDashboard.Interfaces;
using EducationPlatform.Application.AdminDashboard.Models;
using EducationPlatform.Application.AdminDashboard.UseCases.Queries.GetEnrollmentTrend;
using EducationPlatform.UnitTests.Application.CourseInvitations;
using Moq;

namespace EducationPlatform.UnitTests.Application.AdminDashboard;

public sealed class GetEnrollmentTrendQueryHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 9, 30, 0, TimeSpan.Zero);

    private readonly Mock<IAdminDashboardReadRepository> dashboard = new(MockBehavior.Strict);

    [Fact]
    public async Task Handle_Admin_FillsThePeriodsAndAddsUpTheTotals()
    {
        IReadOnlyList<DateTimeOffset>? starts = null;
        dashboard
            .Setup(x => x.GetTrendCountsAsync(It.IsAny<IReadOnlyList<DateTimeOffset>>(), It.IsAny<CancellationToken>()))
            .Callback<IReadOnlyList<DateTimeOffset>, CancellationToken>((value, _) => starts = value)
            .ReturnsAsync(new TrendCounts(
                new Dictionary<int, int> { [19] = 1, [29] = 5 },
                new Dictionary<int, int> { [19] = 2, [29] = 3 }));

        var result = await Handle("Admin", new GetEnrollmentTrendQuery(null, "Europe/Chisinau"));

        Assert.True(result.Succeeded);
        Assert.Equal(TrendRange.Last30Days, result.Range);
        Assert.Equal("Europe/Chisinau", result.TimeZone);
        Assert.Equal(30, result.Periods!.Count);
        Assert.Equal(new PeriodCount(new DateOnly(2026, 12, 11), 5, 3), result.Periods[^1]);
        Assert.Equal(new PeriodCount(new DateOnly(2026, 12, 1), 1, 2), result.Periods[19]);
        Assert.Equal(6, result.TotalEnrollments);
        Assert.Equal(5, result.TotalRegistrations);
        Assert.Equal(Now, result.GeneratedAt);

        Assert.Equal(30, starts!.Count);
        Assert.Equal(new DateTimeOffset(2026, 12, 10, 22, 0, 0, TimeSpan.Zero), starts[^1]);
    }

    [Fact]
    public async Task Handle_ReadsTheRangeIgnoringCase()
    {
        dashboard
            .Setup(x => x.GetTrendCountsAsync(It.IsAny<IReadOnlyList<DateTimeOffset>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TrendCounts(new Dictionary<int, int>(), new Dictionary<int, int>()));

        var result = await Handle("Admin", new GetEnrollmentTrendQuery("last12weeks", "UTC"));

        Assert.Equal(TrendRange.Last12Weeks, result.Range);
        Assert.Equal(12, result.Periods!.Count);
        Assert.Equal(0, result.TotalEnrollments);
    }

    [Theory]
    [InlineData("Teacher")]
    [InlineData("Student")]
    public async Task Handle_NotAdmin_IsForbiddenAndReadsNothing(string role)
    {
        var result = await Handle(role, new GetEnrollmentTrendQuery(null, "UTC"));

        Assert.False(result.Succeeded);
        Assert.Equal(GetEnrollmentTrendError.Forbidden, result.Error);
        dashboard.VerifyNoOtherCalls();
    }

    private Task<GetEnrollmentTrendResult> Handle(string role, GetEnrollmentTrendQuery query) =>
        new GetEnrollmentTrendQueryHandler(
                new TestUser(Guid.NewGuid(), role),
                dashboard.Object,
                new TestClock(Now))
            .Handle(query, CancellationToken.None);
}

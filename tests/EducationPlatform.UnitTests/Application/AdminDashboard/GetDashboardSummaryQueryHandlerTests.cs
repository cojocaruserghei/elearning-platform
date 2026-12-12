using EducationPlatform.Application.AdminDashboard.Interfaces;
using EducationPlatform.Application.AdminDashboard.Models;
using EducationPlatform.Application.AdminDashboard.UseCases.Queries.GetDashboardSummary;
using EducationPlatform.UnitTests.Application.CourseInvitations;
using Moq;

namespace EducationPlatform.UnitTests.Application.AdminDashboard;

public sealed class GetDashboardSummaryQueryHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 9, 30, 0, TimeSpan.Zero);

    private readonly Mock<IAdminDashboardReadRepository> dashboard = new(MockBehavior.Strict);

    [Fact]
    public async Task Handle_Admin_ReturnsTheCountsAndWhenTheyWereRead()
    {
        var counts = new DashboardCounts(3, 5, 2, 10, 6, 4, 7200, 7, 14_680_064);
        dashboard.Setup(x => x.GetCountsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(counts);

        var result = await Handle("Admin");

        Assert.True(result.Succeeded);
        Assert.Equal(counts, result.Counts);
        Assert.Equal(10, result.Counts!.TotalCourses);
        Assert.Equal(4, result.Counts.NotEnrolledStudents);
        Assert.Equal(Now, result.GeneratedAt);
    }

    [Fact]
    public void NotEnrolledStudents_IsNeverNegative()
    {
        Assert.Equal(0, new DashboardCounts(0, 0, 0, 1, 2, 0, 0, 0, 0).NotEnrolledStudents);
    }

    [Theory]
    [InlineData("Teacher")]
    [InlineData("Student")]
    public async Task Handle_NotAdmin_IsForbiddenAndReadsNothing(string role)
    {
        var result = await Handle(role);

        Assert.False(result.Succeeded);
        Assert.Equal(GetDashboardSummaryError.Forbidden, result.Error);
        dashboard.VerifyNoOtherCalls();
    }

    private Task<GetDashboardSummaryResult> Handle(string role) =>
        new GetDashboardSummaryQueryHandler(
                new TestUser(Guid.NewGuid(), role),
                dashboard.Object,
                new TestClock(Now))
            .Handle(new GetDashboardSummaryQuery(), CancellationToken.None);
}

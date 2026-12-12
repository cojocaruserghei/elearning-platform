using EducationPlatform.Application.AdminDashboard.Interfaces;
using EducationPlatform.Application.AdminDashboard.Models;
using EducationPlatform.Application.AdminDashboard.UseCases.Queries.GetCourseEnrollmentStats;
using EducationPlatform.Domain.Enums;
using EducationPlatform.UnitTests.Application.CourseInvitations;
using Moq;

namespace EducationPlatform.UnitTests.Application.AdminDashboard;

public sealed class GetCourseEnrollmentStatsQueryHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 9, 30, 0, TimeSpan.Zero);

    private readonly Mock<IAdminDashboardReadRepository> dashboard = new(MockBehavior.Strict);

    [Fact]
    public async Task Handle_Admin_ReturnsTheGroupsAndTheTopFive()
    {
        var top = new TopCourseRow(Guid.NewGuid(), "Algebra", CourseStatus.Published, "Maria", 60);
        dashboard
            .Setup(x => x.GetActiveEnrollmentCountsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([60, 0, 3]);
        dashboard.Setup(x => x.GetTopCoursesAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync([top]);

        var result = await Handle("Admin");

        Assert.True(result.Succeeded);
        Assert.Equal([1, 1, 0, 1], result.SizeGroups!.Select(group => group.CourseCount));
        Assert.Equal(top, Assert.Single(result.TopCourses!));
        Assert.Equal(Now, result.GeneratedAt);
    }

    [Theory]
    [InlineData("Teacher")]
    [InlineData("Student")]
    public async Task Handle_NotAdmin_IsForbiddenAndReadsNothing(string role)
    {
        var result = await Handle(role);

        Assert.False(result.Succeeded);
        Assert.Equal(GetCourseEnrollmentStatsError.Forbidden, result.Error);
        dashboard.VerifyNoOtherCalls();
    }

    private Task<GetCourseEnrollmentStatsResult> Handle(string role) =>
        new GetCourseEnrollmentStatsQueryHandler(
                new TestUser(Guid.NewGuid(), role),
                dashboard.Object,
                new TestClock(Now))
            .Handle(new GetCourseEnrollmentStatsQuery(), CancellationToken.None);
}

using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.CourseSessions.Models;
using EducationPlatform.Application.CourseSessions.UseCases.Queries.GetLiveCourseSessions;
using Moq;

namespace EducationPlatform.UnitTests.Application.CourseSessions;

public sealed class GetLiveCourseSessionsQueryHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 9, 0, 0, TimeSpan.Zero);

    private readonly Mock<ICurrentUser> currentUser = new();
    private readonly Mock<ICourseSessionRepository> repository = new();

    private GetLiveCourseSessionsQueryHandler CreateHandler() => new(currentUser.Object, repository.Object);

    [Fact]
    public async Task Handle_Admin_ReturnsThePage()
    {
        // Arrange
        SetupUser("Admin");
        var live = CreateLiveSession();
        repository
            .Setup(x => x.GetLivePageAsync(2, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync(((IReadOnlyList<LiveCourseSession>)[live], 21));

        // Act
        var result = await CreateHandler().Handle(new GetLiveCourseSessionsQuery(2, 20), CancellationToken.None);

        // Assert
        Assert.True(result.Succeeded);
        Assert.Same(live, Assert.Single(result.Items));
        Assert.Equal(21, result.TotalCount);
        Assert.Equal(2, result.Page);
        Assert.Equal(20, result.PageSize);
        Assert.Equal(2, result.TotalPages);
    }

    [Fact]
    public async Task Handle_AdminWithNothingLive_ReturnsAnEmptyPage()
    {
        // Arrange
        SetupUser("Admin");
        repository
            .Setup(x => x.GetLivePageAsync(1, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync(((IReadOnlyList<LiveCourseSession>)[], 0));

        // Act
        var result = await CreateHandler().Handle(new GetLiveCourseSessionsQuery(), CancellationToken.None);

        // Assert
        Assert.True(result.Succeeded);
        Assert.Empty(result.Items);
        Assert.Equal(0, result.TotalPages);
    }

    [Theory]
    [InlineData("Teacher")]
    [InlineData("Student")]
    public async Task Handle_NotAdmin_IsForbiddenWithoutQuerying(string role)
    {
        // Arrange
        SetupUser(role);

        // Act
        var result = await CreateHandler().Handle(new GetLiveCourseSessionsQuery(), CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(GetLiveCourseSessionsError.Forbidden, result.Error);
        repository.Verify(
            x => x.GetLivePageAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_Unauthenticated_IsForbidden()
    {
        // Arrange
        currentUser.Setup(x => x.IsAuthenticated).Returns(false);

        // Act
        var result = await CreateHandler().Handle(new GetLiveCourseSessionsQuery(), CancellationToken.None);

        // Assert
        Assert.Equal(GetLiveCourseSessionsError.Forbidden, result.Error);
    }

    internal static LiveCourseSession CreateLiveSession() => new(
        Guid.NewGuid(),
        Guid.NewGuid(),
        "Algebra I",
        "Week 3",
        Guid.NewGuid(),
        "Ana Popescu",
        Now,
        Now.AddHours(1),
        Now.AddMinutes(-8),
        Guid.NewGuid());

    private void SetupUser(string role)
    {
        currentUser.Setup(x => x.IsAuthenticated).Returns(true);
        currentUser.Setup(x => x.UserId).Returns(Guid.NewGuid());
        currentUser.Setup(x => x.IsInRole(role)).Returns(true);
    }
}

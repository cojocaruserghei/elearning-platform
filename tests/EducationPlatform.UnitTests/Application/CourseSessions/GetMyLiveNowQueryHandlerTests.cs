using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.CourseSessions.Models;
using EducationPlatform.Application.CourseSessions.UseCases.Queries.GetMyLiveNow;
using EducationPlatform.Domain.Enums;
using EducationPlatform.UnitTests.Application.CourseInvitations;
using Moq;

namespace EducationPlatform.UnitTests.Application.CourseSessions;

/// <summary>018 research R1–R2: role scope, server time and the seven-day bound.</summary>
public sealed class GetMyLiveNowQueryHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 10, 0, 0, TimeSpan.Zero);

    private readonly Guid userId = Guid.NewGuid();
    private readonly Mock<ICurrentUser> currentUser = new();
    private readonly Mock<ICourseSessionRepository> sessionRepository = new(MockBehavior.Strict);
    private readonly TestClock timeProvider = new(Now);

    [Theory]
    [InlineData(new[] { "Teacher" }, true, false)]
    [InlineData(new[] { "Student" }, false, true)]
    [InlineData(new[] { "Teacher", "Student" }, true, true)]
    [InlineData(new[] { "Admin", "Teacher" }, true, false)]
    public async Task Handle_TeacherOrStudent_ScopesByRolesWithServerTime(
        string[] roles,
        bool includeTaught,
        bool includeEnrolled)
    {
        AuthenticateAs(roles);
        var live = new[] { CreateSession(CourseSessionStatus.Live, isTeaching: includeTaught) };
        var upcoming = new[]
        {
            CreateSession(CourseSessionStatus.Scheduled, isTeaching: true),
            CreateSession(CourseSessionStatus.Scheduled, isTeaching: false),
        };
        sessionRepository
            .Setup(repository => repository.GetLiveNowForUserAsync(
                userId,
                includeTaught,
                includeEnrolled,
                Now,
                Now.AddDays(7),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((live, upcoming));

        var result = await CreateHandler().Handle(new GetMyLiveNowQuery(), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Null(result.Error);
        Assert.Equal(Now, result.Now);
        Assert.Equal(live, result.Live);
        Assert.Equal(upcoming, result.Upcoming);
        Assert.Equal([true, false], result.Upcoming.Select(session => session.IsTeaching));
    }

    [Fact]
    public async Task Handle_TeacherAndStudent_KeepsEachSessionOnceAsTheRepositoryReturnsIt()
    {
        AuthenticateAs("Teacher", "Student");
        var taught = CreateSession(CourseSessionStatus.Scheduled, isTeaching: true);
        var attended = CreateSession(CourseSessionStatus.Scheduled, isTeaching: false);
        sessionRepository
            .Setup(repository => repository.GetLiveNowForUserAsync(
                userId, true, true, Now, Now.AddDays(7), It.IsAny<CancellationToken>()))
            .ReturnsAsync(([], [taught, attended]));

        var result = await CreateHandler().Handle(new GetMyLiveNowQuery(), CancellationToken.None);

        Assert.Equal([taught.SessionId, attended.SessionId], result.Upcoming.Select(session => session.SessionId));
        Assert.Equal([true, false], result.Upcoming.Select(session => session.IsTeaching));
    }

    [Fact]
    public async Task Handle_AdminOnly_ReturnsForbidden()
    {
        AuthenticateAs("Admin");

        await AssertForbiddenAsync();
    }

    [Fact]
    public async Task Handle_NoRecognizedRole_ReturnsForbidden()
    {
        AuthenticateAs("Guest");

        await AssertForbiddenAsync();
    }

    [Fact]
    public async Task Handle_Unauthenticated_ReturnsForbidden()
    {
        currentUser.SetupGet(user => user.IsAuthenticated).Returns(false);

        await AssertForbiddenAsync();
    }

    /// <summary>A Live or Scheduled session as the repository returns it.</summary>
    internal static LiveNowSession CreateSession(CourseSessionStatus status, bool isTeaching)
    {
        var startsAt = status == CourseSessionStatus.Live ? Now.AddMinutes(-30) : Now.AddHours(4);

        return new LiveNowSession(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Algebra I",
            "Week 3",
            startsAt,
            startsAt.AddHours(1),
            status,
            status == CourseSessionStatus.Live ? Now.AddMinutes(-28) : null,
            status == CourseSessionStatus.Live ? Guid.NewGuid() : null,
            isTeaching);
    }

    private async Task AssertForbiddenAsync()
    {
        var result = await CreateHandler().Handle(new GetMyLiveNowQuery(), CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(GetMyLiveNowError.Forbidden, result.Error);
        Assert.Empty(result.Live);
        Assert.Empty(result.Upcoming);
    }

    private GetMyLiveNowQueryHandler CreateHandler() =>
        new(currentUser.Object, timeProvider, sessionRepository.Object);

    private void AuthenticateAs(params string[] roles)
    {
        currentUser.SetupGet(user => user.IsAuthenticated).Returns(true);
        currentUser.SetupGet(user => user.UserId).Returns(userId);
        currentUser.Setup(user => user.IsInRole(It.IsAny<string>())).Returns<string>(roles.Contains);
    }
}

using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseSessions.DTO;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.CourseSessions.UseCases.Queries.GetMyCourseSessions;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.CourseSessions;

/// <summary>003 FR-013, and spec 010 research R1–R2: role scope, several statuses and IsTeaching.</summary>
public sealed class GetMyCourseSessionsQueryHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset From = Now;
    private static readonly DateTimeOffset To = Now.AddDays(7);

    private readonly Guid userId = Guid.NewGuid();
    private readonly Guid otherTeacherId = Guid.NewGuid();
    private readonly Mock<ICurrentUser> currentUser = new();
    private readonly Mock<ICourseSessionRepository> sessionRepository = new(MockBehavior.Strict);
    private readonly IReadOnlyList<CourseSessionWithCourse> sessions;

    public GetMyCourseSessionsQueryHandlerTests()
    {
        sessions =
        [
            Row("Algebra", userId),
            Row("Physics", otherTeacherId)
        ];
    }

    [Fact]
    public async Task Handle_Admin_ReturnsEverySession_MarkingOnlyOwnCoursesAsTeaching()
    {
        AuthenticateAs("Admin", "Teacher");
        sessionRepository
            .Setup(repository => repository.GetAllWithCoursesAsync(
                It.Is<CourseSessionRange>(range => Matches(range, CourseSessionStatus.Scheduled)),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(sessions);

        var result = await CreateHandler().Handle(Query(CourseSessionStatus.Scheduled), CancellationToken.None);

        AssertSessions(result, teaching: [true, false]);
    }

    [Theory]
    [InlineData(new[] { "Teacher" }, true, false)]
    [InlineData(new[] { "Student" }, false, true)]
    [InlineData(new[] { "Teacher", "Student" }, true, true)]
    public async Task Handle_TeacherOrStudent_ScopesByRoles(string[] roles, bool includeTaught, bool includeEnrolled)
    {
        AuthenticateAs(roles);
        sessionRepository
            .Setup(repository => repository.GetForUserWithCoursesAsync(
                userId,
                includeTaught,
                includeEnrolled,
                It.Is<CourseSessionRange>(range => Matches(range, CourseSessionStatus.Scheduled)),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(sessions);

        var result = await CreateHandler().Handle(Query(CourseSessionStatus.Scheduled), CancellationToken.None);

        AssertSessions(result, teaching: [true, false]);
    }

    [Fact]
    public async Task Handle_SeveralStatuses_PassesThemOnceEach()
    {
        AuthenticateAs("Student");
        sessionRepository
            .Setup(repository => repository.GetForUserWithCoursesAsync(
                userId,
                false,
                true,
                It.Is<CourseSessionRange>(range =>
                    Matches(range, CourseSessionStatus.Scheduled, CourseSessionStatus.Live)),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(sessions);

        var result = await CreateHandler().Handle(
            Query(CourseSessionStatus.Scheduled, CourseSessionStatus.Live, CourseSessionStatus.Scheduled),
            CancellationToken.None);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task Handle_NoStatusFilter_PassesNoStatuses()
    {
        AuthenticateAs("Student");
        sessionRepository
            .Setup(repository => repository.GetForUserWithCoursesAsync(
                userId,
                false,
                true,
                It.Is<CourseSessionRange>(range => Matches(range)),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(sessions);

        var result = await CreateHandler().Handle(new GetMyCourseSessionsQuery(From, To), CancellationToken.None);

        Assert.True(result.Succeeded);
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

    private void AssertSessions(GetMyCourseSessionsResult result, bool[] teaching)
    {
        Assert.True(result.Succeeded);
        Assert.Null(result.Error);
        Assert.Equal(sessions, result.Sessions.Select(session => session.Item));
        Assert.Equal(teaching, result.Sessions.Select(session => session.IsTeaching));
    }

    private async Task AssertForbiddenAsync()
    {
        var result = await CreateHandler().Handle(Query(CourseSessionStatus.Scheduled), CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(GetMyCourseSessionsError.Forbidden, result.Error);
        Assert.Empty(result.Sessions);
    }

    private static bool Matches(CourseSessionRange range, params CourseSessionStatus[] statuses) =>
        range.From == From &&
        range.To == To &&
        range.Statuses.Order().SequenceEqual(statuses.Order());

    private static GetMyCourseSessionsQuery Query(params CourseSessionStatus[] statuses) =>
        new(From, To, statuses);

    private static CourseSessionWithCourse Row(string courseTitle, Guid teacherId) =>
        new(
            CourseSession.Create(Guid.NewGuid(), "Lesson 1", null, Now.AddDays(1), Now.AddDays(1).AddHours(1), Now),
            courseTitle,
            teacherId,
            "Ana Teacher",
            null);

    private GetMyCourseSessionsQueryHandler CreateHandler() =>
        new(currentUser.Object, sessionRepository.Object);

    private void AuthenticateAs(params string[] roles)
    {
        currentUser.SetupGet(user => user.IsAuthenticated).Returns(true);
        currentUser.SetupGet(user => user.UserId).Returns(userId);
        currentUser.Setup(user => user.IsInRole(It.IsAny<string>())).Returns<string>(roles.Contains);
    }
}

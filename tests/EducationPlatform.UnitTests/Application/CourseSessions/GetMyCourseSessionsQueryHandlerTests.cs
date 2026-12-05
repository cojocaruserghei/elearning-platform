using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseSessions.DTO;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.CourseSessions.UseCases.Queries.GetMyCourseSessions;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.CourseSessions;

public sealed class GetMyCourseSessionsQueryHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset From = Now;
    private static readonly DateTimeOffset To = Now.AddDays(7);
    private static readonly CourseSessionRange Range = new(From, To, CourseSessionStatus.Scheduled);

    private readonly Guid userId = Guid.NewGuid();
    private readonly Mock<ICurrentUser> currentUser = new();
    private readonly Mock<ICourseSessionRepository> sessionRepository = new(MockBehavior.Strict);
    private readonly IReadOnlyList<CourseSessionWithCourse> sessions =
    [
        new(
            CourseSession.Create(Guid.NewGuid(), "Lesson 1", null, Now.AddDays(1), Now.AddDays(1).AddHours(1), Now),
            "Algebra",
            "Ana Teacher",
            null)
    ];

    [Fact]
    public async Task Handle_Admin_ReturnsEverySessionInTheRange()
    {
        AuthenticateAs("Admin");
        sessionRepository
            .Setup(repository => repository.GetAllWithCoursesAsync(Range, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sessions);

        await AssertReturnsSessions();
    }

    [Fact]
    public async Task Handle_Teacher_ReturnsSessionsOfOwnCoursesInTheRange()
    {
        AuthenticateAs("Teacher");
        sessionRepository
            .Setup(repository => repository.GetByTeacherWithCoursesAsync(userId, Range, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sessions);

        await AssertReturnsSessions();
    }

    [Fact]
    public async Task Handle_Student_ReturnsSessionsOfActivelyEnrolledCoursesInTheRange()
    {
        AuthenticateAs("Student");
        sessionRepository
            .Setup(repository => repository.GetByStudentWithCoursesAsync(userId, Range, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sessions);

        await AssertReturnsSessions();
    }

    [Fact]
    public async Task Handle_NoStatusFilter_PassesNullStatus()
    {
        AuthenticateAs("Student");
        sessionRepository
            .Setup(repository => repository.GetByStudentWithCoursesAsync(
                userId,
                new CourseSessionRange(From, To, null),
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

    private async Task AssertReturnsSessions()
    {
        var result = await CreateHandler().Handle(Query(), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Null(result.Error);
        Assert.Same(sessions, result.Sessions);
    }

    private async Task AssertForbiddenAsync()
    {
        var result = await CreateHandler().Handle(Query(), CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(GetMyCourseSessionsError.Forbidden, result.Error);
        Assert.Empty(result.Sessions);
    }

    private static GetMyCourseSessionsQuery Query() =>
        new(From, To, CourseSessionStatus.Scheduled);

    private GetMyCourseSessionsQueryHandler CreateHandler() =>
        new(currentUser.Object, sessionRepository.Object);

    private void AuthenticateAs(string role)
    {
        currentUser.SetupGet(user => user.IsAuthenticated).Returns(true);
        currentUser.SetupGet(user => user.UserId).Returns(userId);
        currentUser.Setup(user => user.IsInRole(It.IsAny<string>())).Returns<string>(r => r == role);
    }
}

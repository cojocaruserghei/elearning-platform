using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.CourseSessions.UseCases.Commands.CancelCourseSession;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.CourseSessions;

public sealed class CancelCourseSessionCommandHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    private readonly Guid teacherId = Guid.NewGuid();
    private readonly Mock<ICurrentUser> currentUser = new();
    private readonly Mock<ICourseRepository> courseRepository = new();
    private readonly Mock<ICourseSessionRepository> sessionRepository = new();
    private readonly Mock<IUnitOfWork> unitOfWork = new();
    private readonly Mock<TimeProvider> timeProvider = new();
    private readonly Mock<ISessionChangeNotifier> notifier = new();

    public CancelCourseSessionCommandHandlerTests()
    {
        timeProvider.Setup(provider => provider.GetUtcNow()).Returns(Now);
        AuthenticateAs(teacherId, "Teacher");
    }

    [Fact]
    public async Task Handle_ScheduledSessionOfOwnCourse_CancelsAndSaves()
    {
        // Arrange
        var (course, session) = ArrangeScheduledSession();

        // Act
        var result = await CreateHandler().Handle(Command(course.Id, session.Id), CancellationToken.None);

        // Assert
        Assert.True(result.Succeeded);
        Assert.Null(result.Error);
        Assert.Equal(CourseSessionStatus.Cancelled, session.Status);
        Assert.Equal("Teacher is ill", session.LastChangeReason);
        Assert.Equal(Now, session.UpdatedAt);
        unitOfWork.Verify(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_Success_NotifiesWithTheReason_BeforeSaving()
    {
        var (course, session) = ArrangeScheduledSession();
        var calls = new List<string>();
        notifier
            .Setup(n => n.SessionCancelledAsync(course, session, "Teacher is ill", It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add($"notify {session.Status}"))
            .Returns(Task.CompletedTask);
        unitOfWork
            .Setup(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("save"))
            .ReturnsAsync(1);

        await CreateHandler().Handle(Command(course.Id, session.Id), CancellationToken.None);

        Assert.Equal(["notify Cancelled", "save"], calls);
    }

    [Fact]
    public async Task Handle_AdminOfAnotherTeachersCourse_Succeeds()
    {
        var (course, session) = ArrangeScheduledSession();
        AuthenticateAs(Guid.NewGuid(), "Admin");

        var result = await CreateHandler().Handle(Command(course.Id, session.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task Handle_Unauthenticated_ReturnsForbidden()
    {
        var (course, session) = ArrangeScheduledSession();
        currentUser.SetupGet(user => user.IsAuthenticated).Returns(false);

        await AssertFailsWith(CancelCourseSessionError.Forbidden, course.Id, session.Id);
    }

    [Fact]
    public async Task Handle_CourseMissing_ReturnsCourseNotFound()
    {
        await AssertFailsWith(CancelCourseSessionError.CourseNotFound, Guid.NewGuid(), Guid.NewGuid());
    }

    [Theory]
    [InlineData("Teacher")]
    [InlineData("Student")]
    public async Task Handle_NotOwnerOrAdmin_ReturnsForbidden(string role)
    {
        var (course, session) = ArrangeScheduledSession();
        AuthenticateAs(Guid.NewGuid(), role);

        await AssertFailsWith(CancelCourseSessionError.Forbidden, course.Id, session.Id);
    }

    [Fact]
    public async Task Handle_SessionMissing_ReturnsSessionNotFound()
    {
        var course = ArrangeCourse();

        await AssertFailsWith(CancelCourseSessionError.SessionNotFound, course.Id, Guid.NewGuid());
    }

    [Fact]
    public async Task Handle_SessionOfAnotherCourse_ReturnsSessionDoesNotBelongToCourse()
    {
        var course = ArrangeCourse();
        var otherSession = ArrangeSession(Guid.NewGuid());

        await AssertFailsWith(CancelCourseSessionError.SessionDoesNotBelongToCourse, course.Id, otherSession.Id);
    }

    [Fact]
    public async Task Handle_LiveSession_ReturnsSessionCannotBeCancelled()
    {
        var (course, session) = ArrangeScheduledSession();
        session.Start(Now.AddMinutes(-5));

        await AssertFailsWith(CancelCourseSessionError.SessionCannotBeCancelled, course.Id, session.Id);
        Assert.Equal(CourseSessionStatus.Live, session.Status);
    }

    [Fact]
    public async Task Handle_AlreadyCancelledSession_ReturnsSessionCannotBeCancelled()
    {
        var (course, session) = ArrangeScheduledSession();
        session.Cancel(Now.AddMinutes(-5));

        await AssertFailsWith(CancelCourseSessionError.SessionCannotBeCancelled, course.Id, session.Id);
    }

    private static CancelCourseSessionCommand Command(Guid courseId, Guid sessionId) =>
        new(courseId, sessionId, "  Teacher is ill  ");

    private async Task AssertFailsWith(CancelCourseSessionError error, Guid courseId, Guid sessionId)
    {
        var result = await CreateHandler().Handle(Command(courseId, sessionId), CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(error, result.Error);
        unitOfWork.Verify(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        notifier.VerifyNoOtherCalls();
    }

    private CancelCourseSessionCommandHandler CreateHandler() =>
        new(currentUser.Object, courseRepository.Object, sessionRepository.Object, unitOfWork.Object, timeProvider.Object, notifier.Object);

    private void AuthenticateAs(Guid userId, string role)
    {
        currentUser.SetupGet(user => user.IsAuthenticated).Returns(true);
        currentUser.SetupGet(user => user.UserId).Returns(userId);
        currentUser.Setup(user => user.IsInRole(It.IsAny<string>())).Returns<string>(r => r == role);
    }

    private Course ArrangeCourse()
    {
        var course = Course.Create("Algebra", null, teacherId, Now.AddDays(-30));
        courseRepository
            .Setup(repository => repository.GetByIdAsync(course.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);
        return course;
    }

    private (Course Course, CourseSession Session) ArrangeScheduledSession()
    {
        var course = ArrangeCourse();
        return (course, ArrangeSession(course.Id));
    }

    private CourseSession ArrangeSession(Guid courseId)
    {
        var session = CourseSession.Create(courseId, "Lesson 1", null, Now.AddDays(1), Now.AddDays(1).AddHours(1), Now.AddDays(-7));
        sessionRepository
            .Setup(repository => repository.GetByIdAsync(session.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(session);
        return session;
    }
}

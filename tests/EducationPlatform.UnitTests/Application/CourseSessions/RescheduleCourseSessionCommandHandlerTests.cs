using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.CourseSessions.UseCases.Commands.RescheduleCourseSession;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Domain.Entities;
using Moq;

namespace EducationPlatform.UnitTests.Application.CourseSessions;

public sealed class RescheduleCourseSessionCommandHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset NewStartsAt = Now.AddDays(3);
    private static readonly DateTimeOffset NewEndsAt = NewStartsAt.AddHours(2);

    private readonly Guid teacherId = Guid.NewGuid();
    private readonly Mock<ICurrentUser> currentUser = new();
    private readonly Mock<ICourseRepository> courseRepository = new();
    private readonly Mock<ICourseSessionRepository> sessionRepository = new();
    private readonly Mock<IUnitOfWork> unitOfWork = new();
    private readonly Mock<TimeProvider> timeProvider = new();
    private readonly Mock<ISessionChangeNotifier> notifier = new();

    public RescheduleCourseSessionCommandHandlerTests()
    {
        timeProvider.Setup(provider => provider.GetUtcNow()).Returns(Now);
        AuthenticateAs(teacherId, "Teacher");
    }

    [Fact]
    public async Task Handle_ScheduledSessionOfOwnCourse_SavesTheNewTimes()
    {
        // Arrange
        var (course, session) = ArrangeScheduledSession();

        // Act
        var result = await CreateHandler().Handle(Command(course.Id, session.Id), CancellationToken.None);

        // Assert
        Assert.True(result.Succeeded);
        Assert.Null(result.Error);
        Assert.Equal(NewStartsAt, session.StartsAt);
        Assert.Equal(NewEndsAt, session.EndsAt);
        Assert.Equal("Room change", session.LastChangeReason);
        Assert.Equal(Now, session.UpdatedAt);
        unitOfWork.Verify(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        sessionRepository.Verify(
            repository => repository.HasOverlappingSessionAsync(teacherId, NewStartsAt, NewEndsAt, session.Id, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_Success_NotifiesWithThePreviousTimes_BeforeSaving()
    {
        var (course, session) = ArrangeScheduledSession();
        var previousStartsAt = session.StartsAt;
        var previousEndsAt = session.EndsAt;
        var calls = new List<string>();
        notifier
            .Setup(n => n.SessionRescheduledAsync(
                course, session, previousStartsAt, previousEndsAt, "Room change", It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add($"notify {session.StartsAt:O}"))
            .Returns(Task.CompletedTask);
        unitOfWork
            .Setup(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("save"))
            .ReturnsAsync(1);

        await CreateHandler().Handle(Command(course.Id, session.Id), CancellationToken.None);

        Assert.Equal([$"notify {NewStartsAt:O}", "save"], calls);
    }

    [Fact]
    public async Task Handle_AdminReschedulingOverlappingTheCourseTeachersSession_ReturnsScheduleOverlap()
    {
        // 003 FR-003b: the course's teacher is checked, not the admin who acts.
        var (course, session) = ArrangeScheduledSession();
        AuthenticateAs(Guid.NewGuid(), "Admin");
        sessionRepository
            .Setup(repository => repository.HasOverlappingSessionAsync(teacherId, NewStartsAt, NewEndsAt, session.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await AssertFailsWith(RescheduleCourseSessionError.ScheduleOverlap, course.Id, session.Id);
        Assert.NotEqual(NewStartsAt, session.StartsAt);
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

        await AssertFailsWith(RescheduleCourseSessionError.Forbidden, course.Id, session.Id);
    }

    [Fact]
    public async Task Handle_CourseMissing_ReturnsCourseNotFound()
    {
        await AssertFailsWith(RescheduleCourseSessionError.CourseNotFound, Guid.NewGuid(), Guid.NewGuid());
    }

    [Theory]
    [InlineData("Teacher")]
    [InlineData("Student")]
    public async Task Handle_NotOwnerOrAdmin_ReturnsForbidden(string role)
    {
        var (course, session) = ArrangeScheduledSession();
        AuthenticateAs(Guid.NewGuid(), role);

        await AssertFailsWith(RescheduleCourseSessionError.Forbidden, course.Id, session.Id);
    }

    [Fact]
    public async Task Handle_SessionMissing_ReturnsSessionNotFound()
    {
        var course = ArrangeCourse();

        await AssertFailsWith(RescheduleCourseSessionError.SessionNotFound, course.Id, Guid.NewGuid());
    }

    [Fact]
    public async Task Handle_SessionOfAnotherCourse_ReturnsSessionDoesNotBelongToCourse()
    {
        var course = ArrangeCourse();
        var otherSession = ArrangeSession(Guid.NewGuid());

        await AssertFailsWith(RescheduleCourseSessionError.SessionDoesNotBelongToCourse, course.Id, otherSession.Id);
        Assert.NotEqual(NewStartsAt, otherSession.StartsAt);
    }

    [Fact]
    public async Task Handle_LiveSession_ReturnsSessionCannotBeRescheduled()
    {
        var (course, session) = ArrangeScheduledSession();
        session.Start(Now);

        await AssertFailsWith(RescheduleCourseSessionError.SessionCannotBeRescheduled, course.Id, session.Id);
    }

    private static RescheduleCourseSessionCommand Command(Guid courseId, Guid sessionId) =>
        new(courseId, sessionId, NewStartsAt, NewEndsAt, "  Room change  ");

    private async Task AssertFailsWith(RescheduleCourseSessionError error, Guid courseId, Guid sessionId)
    {
        var result = await CreateHandler().Handle(Command(courseId, sessionId), CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(error, result.Error);
        unitOfWork.Verify(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        notifier.VerifyNoOtherCalls();
    }

    private RescheduleCourseSessionCommandHandler CreateHandler() =>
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
        var session = CourseSession.Create(courseId, "Lesson 1", null, Now.AddMinutes(10), Now.AddMinutes(70), Now.AddDays(-7));
        sessionRepository
            .Setup(repository => repository.GetByIdAsync(session.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(session);
        return session;
    }
}

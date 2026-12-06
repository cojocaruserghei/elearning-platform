using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.CourseInvitations.Interfaces;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.CourseSessions.UseCases.Commands.StartCourseSession;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Application.Notifications;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Application.Notifications.Payloads;
using EducationPlatform.Application.Recordings.Jobs.StartSessionRecording;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.CourseSessions;

public sealed class StartCourseSessionCommandHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    private readonly Guid teacherId = Guid.NewGuid();
    private readonly Mock<ICurrentUser> currentUser = new();
    private readonly Mock<ICourseRepository> courseRepository = new();
    private readonly Mock<ICourseSessionRepository> sessionRepository = new();
    private readonly Mock<IUnitOfWork> unitOfWork = new();
    private readonly Mock<ILiveClassroomRepository> classroomRepository = new();
    private readonly Mock<ICourseInvitationRepository> invitationRepository = new();
    private readonly Mock<TimeProvider> timeProvider = new();
    private readonly Mock<IJobScheduler> jobScheduler = new();
    private readonly Mock<IEnrollmentRepository> enrollmentRepository = new();
    private readonly Mock<INotificationPublisher> notificationPublisher = new();
    private readonly List<string> calls = [];

    public StartCourseSessionCommandHandlerTests()
    {
        invitationRepository
            .Setup(x => x.GetPendingByCourseForUpdateAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        enrollmentRepository
            .Setup(x => x.GetActiveStudentIdsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        timeProvider.Setup(provider => provider.GetUtcNow()).Returns(Now);
        AuthenticateAs(teacherId, "Teacher");
    }

    [Fact]
    public async Task Handle_ScheduledSessionOfOwnCourse_GoesLiveAndCreatesClassroomInTheSameSave()
    {
        // Arrange
        var (course, session) = ArrangeScheduledSession(Now.AddMinutes(10), Now.AddMinutes(70));
        LiveClassroom? added = null;
        classroomRepository
            .Setup(repository => repository.AddAsync(It.IsAny<LiveClassroom>(), It.IsAny<CancellationToken>()))
            .Callback<LiveClassroom, CancellationToken>((classroom, _) => added = classroom);

        // Act
        var result = await CreateHandler().Handle(
            new StartCourseSessionCommand(course.Id, session.Id),
            CancellationToken.None);

        // Assert
        Assert.True(result.Succeeded);
        Assert.Null(result.Error);
        Assert.Equal(CourseSessionStatus.Live, session.Status);
        Assert.Equal(Now, session.UpdatedAt);
        Assert.NotNull(added);
        Assert.Equal(session.Id, added.CourseSessionId);
        Assert.Equal(LiveClassroomStatus.Open, added.Status);
        Assert.Equal(Now, added.CreatedAt);
        unitOfWork.Verify(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_CourseHasActiveStudents_PublishesOneInAppSessionStartedRequest()
    {
        // Arrange (017 contracts/session-started-notification.md)
        var (course, session) = ArrangeScheduledSession(Now.AddMinutes(10), Now.AddMinutes(70));
        Guid[] students = [Guid.NewGuid(), Guid.NewGuid()];
        enrollmentRepository
            .Setup(x => x.GetActiveStudentIdsAsync(course.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(students);
        LiveClassroom? added = null;
        classroomRepository
            .Setup(repository => repository.AddAsync(It.IsAny<LiveClassroom>(), It.IsAny<CancellationToken>()))
            .Callback<LiveClassroom, CancellationToken>((classroom, _) => added = classroom);
        NotificationRequest? published = null;
        notificationPublisher
            .Setup(x => x.PublishAsync(It.IsAny<NotificationRequest>(), It.IsAny<CancellationToken>()))
            .Callback<NotificationRequest, CancellationToken>((request, _) =>
            {
                published = request;
                calls.Add("publish");
            })
            .Returns(Task.CompletedTask);
        unitOfWork
            .Setup(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("save"))
            .ReturnsAsync(1);

        // Act
        var result = await CreateHandler().Handle(
            new StartCourseSessionCommand(course.Id, session.Id),
            CancellationToken.None);

        // Assert
        Assert.True(result.Succeeded);
        Assert.NotNull(published);
        Assert.NotNull(added);
        Assert.Equal(NotificationType.SessionStarted, published.Type);
        Assert.Equal(students, published.RecipientIds);
        Assert.Null(published.Email);
        Assert.Null(published.CombineKey);
        var payload = Assert.IsType<SessionStartedPayload>(published.Payload);
        Assert.Equal(new SessionStartedPayload(course.Id, course.Title, session.Id, session.Title, added.Id), payload);
        var recipient = new Recipient(students[0], "student@example.test", "Student", null, true);
        Assert.Equal($"session-started:{session.Id}:{students[0]}", published.DedupKey!(recipient));
        Assert.Equal(["publish", "save"], calls);
        notificationPublisher.Verify(
            x => x.PublishAsync(It.IsAny<NotificationRequest>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_CourseHasNoActiveStudents_PublishesNothing()
    {
        // Arrange
        var (course, session) = ArrangeScheduledSession(Now.AddMinutes(10), Now.AddMinutes(70));

        // Act
        var result = await CreateHandler().Handle(
            new StartCourseSessionCommand(course.Id, session.Id),
            CancellationToken.None);

        // Assert
        Assert.True(result.Succeeded);
        notificationPublisher.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_StartRefused_PublishesNothing()
    {
        // Arrange
        var (course, session) = ArrangeScheduledSession(Now.AddHours(2), Now.AddHours(3));

        // Act
        var result = await CreateHandler().Handle(
            new StartCourseSessionCommand(course.Id, session.Id),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        notificationPublisher.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_AdminOfAnotherTeachersCourse_Succeeds()
    {
        // Arrange
        var (course, session) = ArrangeScheduledSession(Now.AddMinutes(10), Now.AddMinutes(70));
        AuthenticateAs(Guid.NewGuid(), "Admin");

        // Act
        var result = await CreateHandler().Handle(
            new StartCourseSessionCommand(course.Id, session.Id),
            CancellationToken.None);

        // Assert
        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task Handle_Unauthenticated_ReturnsForbidden()
    {
        var (course, session) = ArrangeScheduledSession(Now.AddMinutes(10), Now.AddMinutes(70));
        currentUser.SetupGet(user => user.IsAuthenticated).Returns(false);

        await AssertFailsWith(StartCourseSessionError.Forbidden, course.Id, session.Id);
    }

    [Fact]
    public async Task Handle_CourseMissing_ReturnsCourseNotFound()
    {
        await AssertFailsWith(StartCourseSessionError.CourseNotFound, Guid.NewGuid(), Guid.NewGuid());
    }

    [Theory]
    [InlineData("Teacher")]
    [InlineData("Student")]
    public async Task Handle_NotOwnerOrAdmin_ReturnsForbidden(string role)
    {
        var (course, session) = ArrangeScheduledSession(Now.AddMinutes(10), Now.AddMinutes(70));
        AuthenticateAs(Guid.NewGuid(), role);

        await AssertFailsWith(StartCourseSessionError.Forbidden, course.Id, session.Id);
    }

    [Fact]
    public async Task Handle_SessionMissing_ReturnsSessionNotFound()
    {
        var course = ArrangeCourse();

        await AssertFailsWith(StartCourseSessionError.SessionNotFound, course.Id, Guid.NewGuid());
    }

    [Fact]
    public async Task Handle_SessionOfAnotherCourse_ReturnsSessionDoesNotBelongToCourse()
    {
        var course = ArrangeCourse();
        var otherSession = ArrangeSession(Guid.NewGuid(), Now.AddMinutes(10), Now.AddMinutes(70));

        await AssertFailsWith(StartCourseSessionError.SessionDoesNotBelongToCourse, course.Id, otherSession.Id);
    }

    [Fact]
    public async Task Handle_SessionAlreadyLive_ReturnsSessionCannotBeStarted()
    {
        var (course, session) = ArrangeScheduledSession(Now.AddMinutes(10), Now.AddMinutes(70));
        session.Start(Now.AddMinutes(-1));

        await AssertFailsWith(StartCourseSessionError.SessionCannotBeStarted, course.Id, session.Id);
    }

    [Theory]
    [InlineData(15, 75)] // exactly 15 minutes before the start
    [InlineData(-60, 0)] // exactly at the end
    [InlineData(-30, 30)] // halfway through
    public async Task Handle_InsideStartWindow_Succeeds(int startsInMinutes, int endsInMinutes)
    {
        var (course, session) = ArrangeScheduledSession(Now.AddMinutes(startsInMinutes), Now.AddMinutes(endsInMinutes));

        var result = await CreateHandler().Handle(
            new StartCourseSessionCommand(course.Id, session.Id),
            CancellationToken.None);

        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData(16, 76)] // more than 15 minutes early
    [InlineData(-61, -1)] // after the end
    public async Task Handle_OutsideStartWindow_ReturnsOutsideStartWindow(int startsInMinutes, int endsInMinutes)
    {
        var (course, session) = ArrangeScheduledSession(Now.AddMinutes(startsInMinutes), Now.AddMinutes(endsInMinutes));

        await AssertFailsWith(StartCourseSessionError.OutsideStartWindow, course.Id, session.Id);
        Assert.Equal(CourseSessionStatus.Scheduled, session.Status);
    }

    // 008 research R5 and 003 FR-017: the first start expires every Pending invitation in the same save.
    [Fact]
    public async Task Handle_PendingInvitations_AreExpiredBeforeTheSave()
    {
        var (course, session) = ArrangeScheduledSession(Now.AddMinutes(10), Now.AddMinutes(70));
        var invitation = CourseInvitation.CreateForEmail(course.Id, teacherId, "ana@example.com", new string('a', 64), Now.AddDays(-1));
        invitationRepository
            .Setup(x => x.GetPendingByCourseForUpdateAsync(course.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync([invitation]);
        InvitationStatus? statusAtSave = null;
        unitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Callback(() => statusAtSave = invitation.Status)
            .ReturnsAsync(1);

        var result = await CreateHandler().Handle(new StartCourseSessionCommand(course.Id, session.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(InvitationStatus.Expired, statusAtSave);
        Assert.Equal(Now, invitation.RespondedAt);
    }

    [Fact]
    public async Task Handle_Refused_DoesNotTouchInvitations()
    {
        var (course, session) = ArrangeScheduledSession(Now.AddMinutes(10), Now.AddMinutes(70));
        session.Start(Now.AddMinutes(-1));

        await CreateHandler().Handle(new StartCourseSessionCommand(course.Id, session.Id), CancellationToken.None);

        invitationRepository.Verify(
            x => x.GetPendingByCourseForUpdateAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_SessionGoesLive_EnqueuesTheRecordingJobBeforeTheSave()
    {
        // Arrange (013 FR-001: the scheduler hands the job over only after the save commits)
        var (course, session) = ArrangeScheduledSession(Now.AddMinutes(10), Now.AddMinutes(70));
        jobScheduler
            .Setup(scheduler => scheduler.Enqueue(It.IsAny<StartSessionRecordingJob>()))
            .Callback(() => calls.Add("enqueue"));
        unitOfWork
            .Setup(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("save"))
            .ReturnsAsync(1);

        // Act
        var result = await CreateHandler().Handle(
            new StartCourseSessionCommand(course.Id, session.Id),
            CancellationToken.None);

        // Assert
        Assert.True(result.Succeeded);
        jobScheduler.Verify(scheduler => scheduler.Enqueue(new StartSessionRecordingJob(session.Id)), Times.Once);
        Assert.Equal(["enqueue", "save"], calls);
    }

    private async Task AssertFailsWith(StartCourseSessionError error, Guid courseId, Guid sessionId)
    {
        var result = await CreateHandler().Handle(
            new StartCourseSessionCommand(courseId, sessionId),
            CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(error, result.Error);
        classroomRepository.Verify(
            repository => repository.AddAsync(It.IsAny<LiveClassroom>(), It.IsAny<CancellationToken>()),
            Times.Never);
        unitOfWork.Verify(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        jobScheduler.VerifyNoOtherCalls();
    }

    private StartCourseSessionCommandHandler CreateHandler() =>
        new(
            currentUser.Object,
            courseRepository.Object,
            sessionRepository.Object,
            unitOfWork.Object,
            timeProvider.Object,
            classroomRepository.Object,
            invitationRepository.Object,
            jobScheduler.Object,
            enrollmentRepository.Object,
            notificationPublisher.Object);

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

    private (Course Course, CourseSession Session) ArrangeScheduledSession(DateTimeOffset startsAt, DateTimeOffset endsAt)
    {
        var course = ArrangeCourse();
        return (course, ArrangeSession(course.Id, startsAt, endsAt));
    }

    private CourseSession ArrangeSession(Guid courseId, DateTimeOffset startsAt, DateTimeOffset endsAt)
    {
        var session = CourseSession.Create(courseId, "Lesson 1", null, startsAt, endsAt, Now.AddDays(-7));
        sessionRepository
            .Setup(repository => repository.GetByIdAsync(session.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(session);
        return session;
    }
}

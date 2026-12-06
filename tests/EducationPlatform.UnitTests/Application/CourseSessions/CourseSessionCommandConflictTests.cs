using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseInvitations.Interfaces;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.CourseSessions.UseCases.Commands.CancelCourseSession;
using EducationPlatform.Application.CourseSessions.UseCases.Commands.CompleteCourseSession;
using EducationPlatform.Application.CourseSessions.UseCases.Commands.RescheduleCourseSession;
using EducationPlatform.Application.CourseSessions.UseCases.Commands.StartCourseSession;
using EducationPlatform.Application.CourseSessions.UseCases.Commands.UpdateCourseSessionDetails;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EducationPlatform.UnitTests.Application.CourseSessions;

/// <summary>
/// 003 FR-002 (archived course) and 001 FR-006a (a session command that loses the race with archiving)
/// for the session commands that change an existing session.
/// </summary>
public sealed class CourseSessionCommandConflictTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    private readonly Guid teacherId = Guid.NewGuid();
    private readonly Mock<ICurrentUser> currentUser = new();
    private readonly Mock<ICourseRepository> courseRepository = new();
    private readonly Mock<ICourseSessionRepository> sessionRepository = new();
    private readonly Mock<IUnitOfWork> unitOfWork = new();
    private readonly Mock<ILiveClassroomRepository> classroomRepository = new();
    private readonly Mock<ICourseInvitationRepository> invitationRepository = new();
    private readonly Mock<IClassroomHandRaiseStore> handRaiseStore = new();
    private readonly Mock<IJobScheduler> jobScheduler = new();
    private readonly FixedTimeProvider timeProvider = new(Now);

    public CourseSessionCommandConflictTests()
    {
        invitationRepository
            .Setup(x => x.GetPendingByCourseForUpdateAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        currentUser.SetupGet(user => user.IsAuthenticated).Returns(true);
        currentUser.SetupGet(user => user.UserId).Returns(teacherId);
        currentUser.Setup(user => user.IsInRole(It.IsAny<string>())).Returns<string>(role => role == "Teacher");
    }

    // --- Archived course (checked before the session status) ---

    [Fact]
    public async Task UpdateDetails_ArchivedCourse_ReturnsCourseArchived()
    {
        // Arrange
        var (course, session) = ArrangeArchivedCourseWithCancelledSession();

        // Act
        var result = await CreateUpdateHandler().Handle(
            new UpdateCourseSessionDetailsCommand(course.Id, session.Id, "New title", null),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(UpdateCourseSessionDetailsError.CourseArchived, result.Error);
        VerifyNotSaved();
    }

    [Fact]
    public async Task Reschedule_ArchivedCourse_ReturnsCourseArchived()
    {
        // Arrange
        var (course, session) = ArrangeArchivedCourseWithCancelledSession();

        // Act
        var result = await CreateRescheduleHandler().Handle(
            new RescheduleCourseSessionCommand(course.Id, session.Id, Now.AddDays(2), Now.AddDays(2).AddHours(1), "Room change"),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(RescheduleCourseSessionError.CourseArchived, result.Error);
        VerifyNotSaved();
    }

    [Fact]
    public async Task Start_ArchivedCourse_ReturnsCourseArchived()
    {
        // Arrange
        var (course, session) = ArrangeArchivedCourseWithCancelledSession();

        // Act
        var result = await CreateStartHandler().Handle(
            new StartCourseSessionCommand(course.Id, session.Id),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(StartCourseSessionError.CourseArchived, result.Error);
        classroomRepository.Verify(
            repository => repository.AddAsync(It.IsAny<LiveClassroom>(), It.IsAny<CancellationToken>()),
            Times.Never);
        VerifyNotSaved();
    }

    [Fact]
    public async Task Complete_ArchivedCourse_ReturnsCourseArchived()
    {
        // Arrange
        var course = ArrangeCourse();
        var session = ArrangeSession(course.Id);
        session.Start(Now.AddMinutes(-50));
        session.Complete(Now.AddMinutes(-5));
        course.Archive(Now.AddMinutes(-1));

        // Act
        var result = await CreateCompleteHandler().Handle(
            new CompleteCourseSessionCommand(course.Id, session.Id),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(CompleteCourseSessionError.CourseArchived, result.Error);
        jobScheduler.VerifyNoOtherCalls();
        VerifyNotSaved();
    }

    [Fact]
    public async Task Cancel_ArchivedCourse_ReturnsCourseArchived()
    {
        // Arrange
        var (course, session) = ArrangeArchivedCourseWithCancelledSession();

        // Act
        var result = await CreateCancelHandler().Handle(
            new CancelCourseSessionCommand(course.Id, session.Id, "Teacher is ill"),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(CancelCourseSessionError.CourseArchived, result.Error);
        VerifyNotSaved();
    }

    // --- Lost race: the save finds a row changed since it was read ---

    [Fact]
    public async Task UpdateDetails_SaveConflicts_ReturnsConcurrentChange()
    {
        // Arrange
        var course = ArrangeCourse();
        var session = ArrangeSession(course.Id);
        ArrangeSaveConflict();

        // Act
        var result = await CreateUpdateHandler().Handle(
            new UpdateCourseSessionDetailsCommand(course.Id, session.Id, "New title", null),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(UpdateCourseSessionDetailsError.ConcurrentChange, result.Error);
    }

    [Fact]
    public async Task Reschedule_SaveConflicts_ReturnsConcurrentChange()
    {
        // Arrange
        var course = ArrangeCourse();
        var session = ArrangeSession(course.Id);
        ArrangeSaveConflict();

        // Act
        var result = await CreateRescheduleHandler().Handle(
            new RescheduleCourseSessionCommand(course.Id, session.Id, Now.AddDays(2), Now.AddDays(2).AddHours(1), "Room change"),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(RescheduleCourseSessionError.ConcurrentChange, result.Error);
    }

    [Fact]
    public async Task Start_SaveConflicts_ReturnsConcurrentChange()
    {
        // Arrange
        var course = ArrangeCourse();
        var session = ArrangeSession(course.Id);
        ArrangeSaveConflict();

        // Act
        var result = await CreateStartHandler().Handle(
            new StartCourseSessionCommand(course.Id, session.Id),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(StartCourseSessionError.ConcurrentChange, result.Error);
    }

    [Fact]
    public async Task Complete_SaveConflicts_ReturnsConcurrentChangeAndKeepsHandRaises()
    {
        // Arrange
        var course = ArrangeCourse();
        var session = ArrangeSession(course.Id);
        session.Start(Now.AddMinutes(-50));
        var classroom = LiveClassroom.Create(session.Id, Now.AddMinutes(-50));
        classroomRepository
            .Setup(repository => repository.GetByCourseSessionIdAsync(session.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(classroom);
        ArrangeSaveConflict();

        // Act
        var result = await CreateCompleteHandler().Handle(
            new CompleteCourseSessionCommand(course.Id, session.Id),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(CompleteCourseSessionError.ConcurrentChange, result.Error);
        handRaiseStore.Verify(
            store => store.ClearAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Cancel_SaveConflicts_ReturnsConcurrentChange()
    {
        // Arrange
        var course = ArrangeCourse();
        var session = ArrangeSession(course.Id);
        ArrangeSaveConflict();

        // Act
        var result = await CreateCancelHandler().Handle(
            new CancelCourseSessionCommand(course.Id, session.Id, "Teacher is ill"),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(CancelCourseSessionError.ConcurrentChange, result.Error);
    }

    private UpdateCourseSessionDetailsCommandHandler CreateUpdateHandler() =>
        new(currentUser.Object, courseRepository.Object, sessionRepository.Object, unitOfWork.Object, timeProvider);

    private RescheduleCourseSessionCommandHandler CreateRescheduleHandler() =>
        new(
            currentUser.Object,
            courseRepository.Object,
            sessionRepository.Object,
            unitOfWork.Object,
            timeProvider,
            Mock.Of<ISessionChangeNotifier>());

    private StartCourseSessionCommandHandler CreateStartHandler() =>
        new(
            currentUser.Object,
            courseRepository.Object,
            sessionRepository.Object,
            unitOfWork.Object,
            timeProvider,
            classroomRepository.Object,
            invitationRepository.Object,
            jobScheduler.Object,
            Mock.Of<IEnrollmentRepository>(x => x.GetActiveStudentIdsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()) == Task.FromResult<IReadOnlyList<Guid>>(Array.Empty<Guid>())),
            Mock.Of<EducationPlatform.Application.Notifications.Interfaces.INotificationPublisher>());

    private CompleteCourseSessionCommandHandler CreateCompleteHandler() =>
        new(
            currentUser.Object,
            courseRepository.Object,
            sessionRepository.Object,
            unitOfWork.Object,
            timeProvider,
            classroomRepository.Object,
            handRaiseStore.Object,
            jobScheduler.Object,
            Mock.Of<IClassroomNotifier>(),
            NullLogger<CompleteCourseSessionCommandHandler>.Instance);

    private CancelCourseSessionCommandHandler CreateCancelHandler() =>
        new(
            currentUser.Object,
            courseRepository.Object,
            sessionRepository.Object,
            unitOfWork.Object,
            timeProvider,
            Mock.Of<ISessionChangeNotifier>());

    private Course ArrangeCourse()
    {
        var course = Course.Create("Algebra", null, teacherId, Now.AddDays(-30));
        courseRepository
            .Setup(repository => repository.GetByIdAsync(course.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);
        return course;
    }

    private CourseSession ArrangeSession(Guid courseId)
    {
        var session = CourseSession.Create(
            courseId,
            "Lesson 1",
            null,
            // Inside the start window (003 FR-005a), so Start reaches the save.
            Now.AddMinutes(10),
            Now.AddMinutes(70),
            Now.AddDays(-7));
        sessionRepository
            .Setup(repository => repository.GetByIdAsync(session.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(session);
        return session;
    }

    // What archiving leaves behind (001 FR-006a): the course is Archived and its Scheduled sessions are Cancelled.
    // The status check alone would also refuse this session, so getting CourseArchived proves the course is checked first.
    private (Course Course, CourseSession Session) ArrangeArchivedCourseWithCancelledSession()
    {
        var course = ArrangeCourse();
        var session = ArrangeSession(course.Id);
        session.Cancel(Now.AddMinutes(-1));
        course.Archive(Now.AddMinutes(-1));
        return (course, session);
    }

    private void ArrangeSaveConflict() =>
        unitOfWork
            .Setup(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConcurrencyConflictException(new InvalidOperationException("Row version changed.")));

    private void VerifyNotSaved() =>
        unitOfWork.Verify(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}

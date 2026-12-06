using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.CourseSessions.UseCases.Commands.CompleteCourseSession;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Jobs.DeleteClassroomRoom;
using EducationPlatform.Application.Recordings.Jobs.StopSessionRecording;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EducationPlatform.UnitTests.Application.CourseSessions;

public sealed class CompleteCourseSessionCommandHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 10, 0, 0, TimeSpan.Zero);

    private readonly Guid teacherId = Guid.NewGuid();
    private readonly Mock<ICurrentUser> currentUser = new();
    private readonly Mock<ICourseRepository> courseRepository = new();
    private readonly Mock<ICourseSessionRepository> sessionRepository = new();
    private readonly Mock<IUnitOfWork> unitOfWork = new();
    private readonly Mock<TimeProvider> timeProvider = new();
    private readonly Mock<ILiveClassroomRepository> classroomRepository = new();
    private readonly Mock<IClassroomHandRaiseStore> handRaiseStore = new();
    private readonly Mock<IJobScheduler> jobScheduler = new();
    private readonly Mock<IClassroomNotifier> classroomNotifier = new();
    private readonly List<string> calls = [];

    public CompleteCourseSessionCommandHandlerTests()
    {
        timeProvider.Setup(provider => provider.GetUtcNow()).Returns(Now);
        unitOfWork
            .Setup(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("save"))
            .ReturnsAsync(1);
        jobScheduler
            .Setup(scheduler => scheduler.Schedule(It.IsAny<DeleteClassroomRoomJob>(), It.IsAny<DateTimeOffset>()))
            .Callback(() => calls.Add("schedule"));
        handRaiseStore
            .Setup(store => store.ClearAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("clear"))
            .Returns(Task.CompletedTask);
        classroomNotifier
            .Setup(notifier => notifier.ClassroomClosedAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("notify"))
            .Returns(Task.CompletedTask);
        AuthenticateAs(teacherId, "Teacher");
    }

    [Fact]
    public async Task Handle_LiveSessionWithClassroom_ClosesAndSchedulesRoomDeletionBeforeSave()
    {
        var (course, session) = ArrangeLiveSession();
        var classroom = ArrangeOpenClassroom(session);

        var result = await CreateHandler().Handle(new CompleteCourseSessionCommand(course.Id, session.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(CourseSessionStatus.Completed, session.Status);
        Assert.Equal(LiveClassroomStatus.Closed, classroom.Status);
        jobScheduler.Verify(
            scheduler => scheduler.Schedule(
                new DeleteClassroomRoomJob(classroom.Id),
                Now.Add(CompleteCourseSessionCommandHandler.RoomDeletionDelay)),
            Times.Once);
        Assert.Equal(["schedule", "save", "clear", "notify"], calls);
        Assert.Equal(TimeSpan.FromMinutes(5), CompleteCourseSessionCommandHandler.RoomDeletionDelay);
        handRaiseStore.Verify(store => store.ClearAsync(classroom.Id, It.IsAny<CancellationToken>()), Times.Once);
        classroomNotifier.Verify(notifier => notifier.ClassroomClosedAsync(classroom.Id, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Handle_LiveSession_EnqueuesTheStopRecordingJob(bool withClassroom)
    {
        // 013 research R2: a session that never recorded makes the job a no-op.
        var (course, session) = ArrangeLiveSession();
        if (withClassroom)
        {
            ArrangeOpenClassroom(session);
        }

        var result = await CreateHandler().Handle(new CompleteCourseSessionCommand(course.Id, session.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
        jobScheduler.Verify(scheduler => scheduler.Enqueue(new StopSessionRecordingJob(session.Id)), Times.Once);
    }

    [Fact]
    public async Task Handle_ClearingRaisedHandsFails_StillSucceedsAndNotifies()
    {
        // 003 Gap 9: the session is already Completed when Redis fails, so the request must not fail.
        var (course, session) = ArrangeLiveSession();
        var classroom = ArrangeOpenClassroom(session);
        handRaiseStore
            .Setup(store => store.ClearAsync(classroom.Id, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Redis is down."));

        var result = await CreateHandler().Handle(new CompleteCourseSessionCommand(course.Id, session.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(CourseSessionStatus.Completed, session.Status);
        classroomNotifier.Verify(notifier => notifier.ClassroomClosedAsync(classroom.Id, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_NotifyingClientsFails_StillSucceeds()
    {
        var (course, session) = ArrangeLiveSession();
        var classroom = ArrangeOpenClassroom(session);
        classroomNotifier
            .Setup(notifier => notifier.ClassroomClosedAsync(classroom.Id, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("SignalR backplane is down."));

        var result = await CreateHandler().Handle(new CompleteCourseSessionCommand(course.Id, session.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
        unitOfWork.Verify(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_LiveSessionWithoutClassroom_SchedulesNothing()
    {
        var (course, session) = ArrangeLiveSession();

        var result = await CreateHandler().Handle(new CompleteCourseSessionCommand(course.Id, session.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
        jobScheduler.Verify(
            scheduler => scheduler.Schedule(It.IsAny<DeleteClassroomRoomJob>(), It.IsAny<DateTimeOffset>()),
            Times.Never);
        handRaiseStore.VerifyNoOtherCalls();
        classroomNotifier.VerifyNoOtherCalls();
        unitOfWork.Verify(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_AdminOfAnotherTeachersCourse_Succeeds()
    {
        var (course, session) = ArrangeLiveSession();
        AuthenticateAs(Guid.NewGuid(), "Admin");

        var result = await CreateHandler().Handle(new CompleteCourseSessionCommand(course.Id, session.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task Handle_Unauthenticated_ReturnsForbidden()
    {
        var (course, session) = ArrangeLiveSession();
        currentUser.SetupGet(user => user.IsAuthenticated).Returns(false);

        await AssertFailsWith(CompleteCourseSessionError.Forbidden, course.Id, session.Id);
    }

    [Fact]
    public async Task Handle_CourseMissing_ReturnsCourseNotFound()
    {
        await AssertFailsWith(CompleteCourseSessionError.CourseNotFound, Guid.NewGuid(), Guid.NewGuid());
    }

    [Fact]
    public async Task Handle_TeacherOfAnotherCourse_ReturnsForbidden()
    {
        var (course, session) = ArrangeLiveSession();
        AuthenticateAs(Guid.NewGuid(), "Teacher");

        await AssertFailsWith(CompleteCourseSessionError.Forbidden, course.Id, session.Id);
    }

    [Fact]
    public async Task Handle_SessionMissing_ReturnsSessionNotFound()
    {
        var (course, _) = ArrangeLiveSession();

        await AssertFailsWith(CompleteCourseSessionError.SessionNotFound, course.Id, Guid.NewGuid());
    }

    [Fact]
    public async Task Handle_SessionOfAnotherCourse_ReturnsSessionDoesNotBelongToCourse()
    {
        var (course, _) = ArrangeLiveSession();
        var otherSession = CreateSession(Guid.NewGuid());
        otherSession.Start(Now);
        sessionRepository
            .Setup(repository => repository.GetByIdAsync(otherSession.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(otherSession);

        await AssertFailsWith(CompleteCourseSessionError.SessionDoesNotBelongToCourse, course.Id, otherSession.Id);
    }

    [Fact]
    public async Task Handle_SessionNotLive_ReturnsSessionCannotBeCompleted()
    {
        var course = ArrangeCourse();
        var session = CreateSession(course.Id);
        sessionRepository
            .Setup(repository => repository.GetByIdAsync(session.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(session);

        await AssertFailsWith(CompleteCourseSessionError.SessionCannotBeCompleted, course.Id, session.Id);
    }

    private async Task AssertFailsWith(CompleteCourseSessionError error, Guid courseId, Guid sessionId)
    {
        var result = await CreateHandler().Handle(new CompleteCourseSessionCommand(courseId, sessionId), CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(error, result.Error);
        jobScheduler.VerifyNoOtherCalls();
        classroomNotifier.VerifyNoOtherCalls();
        unitOfWork.Verify(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    private CompleteCourseSessionCommandHandler CreateHandler() =>
        new(
            currentUser.Object,
            courseRepository.Object,
            sessionRepository.Object,
            unitOfWork.Object,
            timeProvider.Object,
            classroomRepository.Object,
            handRaiseStore.Object,
            jobScheduler.Object,
            classroomNotifier.Object,
            NullLogger<CompleteCourseSessionCommandHandler>.Instance);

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

    private (Course Course, CourseSession Session) ArrangeLiveSession()
    {
        var course = ArrangeCourse();
        var session = CreateSession(course.Id);
        session.Start(Now.AddMinutes(-50));
        sessionRepository
            .Setup(repository => repository.GetByIdAsync(session.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(session);
        return (course, session);
    }

    private LiveClassroom ArrangeOpenClassroom(CourseSession session)
    {
        var classroom = LiveClassroom.Create(session.Id, Now.AddMinutes(-50));
        classroomRepository
            .Setup(repository => repository.GetByCourseSessionIdAsync(session.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(classroom);
        return classroom;
    }

    private static CourseSession CreateSession(Guid courseId) =>
        CourseSession.Create(courseId, "Lesson 1", null, Now.AddHours(-1), Now.AddHours(1), Now.AddDays(-7));
}

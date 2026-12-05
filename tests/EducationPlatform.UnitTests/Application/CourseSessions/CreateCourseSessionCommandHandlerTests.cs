using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.CourseSessions.UseCases.Commands.CreateCourseSession;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.CourseSessions;

public sealed class CreateCourseSessionCommandHandlerTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private static readonly DateTimeOffset StartsAt = Now.AddDays(1);
    private static readonly DateTimeOffset EndsAt = StartsAt.AddHours(1);

    private readonly Mock<ISessionChangeNotifier> notifier = new();

    [Fact]
    public async Task Handle_AdminCreatingSessionForDraftCourse_ReturnsSuccess()
    {
        var course = CreateCourse(Guid.NewGuid());

        var (handler, sessionRepository, unitOfWork) =
            CreateHandler(course, Guid.NewGuid(), ["Admin"]);

        var result = await handler.Handle(CreateCommand(course.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.NotNull(result.Session);
        Assert.Null(result.Error);
        Assert.Equal(course.Id, result.Session.CourseId);
        Assert.Equal("Live C# session", result.Session.Title);
        Assert.Equal(CourseSessionStatus.Scheduled, result.Session.Status);
        Assert.Equal(Now, result.Session.CreatedAt);

        sessionRepository.Verify(
            x => x.AddAsync(It.IsAny<CourseSession>(), It.IsAny<CancellationToken>()),
            Times.Once);

        VerifySaved(unitOfWork);
    }

    [Fact]
    public async Task Handle_OwnerTeacherCreatingSession_ReturnsSuccess()
    {
        var teacherId = Guid.NewGuid();
        var course = CreateCourse(teacherId);

        var (handler, _, unitOfWork) =
            CreateHandler(course, teacherId, ["Teacher"]);

        var result = await handler.Handle(CreateCommand(course.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.NotNull(result.Session);
        Assert.Equal(course.Id, result.Session.CourseId);

        VerifySaved(unitOfWork);
    }

    [Fact]
    public async Task Handle_AdminCreatingSessionForPublishedCourse_ReturnsSuccess()
    {
        var course = CreateCourse(Guid.NewGuid());
        course.Publish(Now);

        var (handler, _, unitOfWork) =
            CreateHandler(course, Guid.NewGuid(), ["Admin"]);

        var result = await handler.Handle(CreateCommand(course.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
        VerifySaved(unitOfWork);
    }

    [Fact]
    public async Task Handle_TeacherCreatingSessionForAnotherTeachersCourse_ReturnsForbidden()
    {
        var course = CreateCourse(Guid.NewGuid());

        var (handler, sessionRepository, unitOfWork) =
            CreateHandler(course, Guid.NewGuid(), ["Teacher"]);

        var result = await handler.Handle(CreateCommand(course.Id), CancellationToken.None);

        Assert.Equal(CreateCourseSessionError.Forbidden, result.Error);
        VerifyNotAdded(sessionRepository);
        VerifyNotSaved(unitOfWork);
    }

    [Fact]
    public async Task Handle_StudentCreatingSession_ReturnsForbidden()
    {
        var course = CreateCourse(Guid.NewGuid());

        var (handler, sessionRepository, unitOfWork) =
            CreateHandler(course, Guid.NewGuid(), ["Student"]);

        var result = await handler.Handle(CreateCommand(course.Id), CancellationToken.None);

        Assert.Equal(CreateCourseSessionError.Forbidden, result.Error);
        VerifyNotAdded(sessionRepository);
        VerifyNotSaved(unitOfWork);
    }

    [Fact]
    public async Task Handle_UnauthenticatedUser_ReturnsForbidden()
    {
        var course = CreateCourse(Guid.NewGuid());

        var (handler, sessionRepository, unitOfWork) =
            CreateHandler(course, null, [], isAuthenticated: false);

        var result = await handler.Handle(CreateCommand(course.Id), CancellationToken.None);

        Assert.Equal(CreateCourseSessionError.Forbidden, result.Error);
        VerifyNotAdded(sessionRepository);
        VerifyNotSaved(unitOfWork);
    }

    [Fact]
    public async Task Handle_CourseDoesNotExist_ReturnsCourseNotFound()
    {
        var (handler, sessionRepository, unitOfWork) =
            CreateHandler(null, Guid.NewGuid(), ["Admin"]);

        var result = await handler.Handle(
            CreateCommand(Guid.NewGuid()),
            CancellationToken.None);

        Assert.Equal(CreateCourseSessionError.CourseNotFound, result.Error);
        VerifyNotAdded(sessionRepository);
        VerifyNotSaved(unitOfWork);
    }

    [Fact]
    public async Task Handle_ArchivedCourse_ReturnsCourseArchived()
    {
        var course = CreateCourse(Guid.NewGuid());
        course.Archive(Now);

        var (handler, sessionRepository, unitOfWork) =
            CreateHandler(course, Guid.NewGuid(), ["Admin"]);

        var result = await handler.Handle(CreateCommand(course.Id), CancellationToken.None);

        Assert.Equal(CreateCourseSessionError.CourseArchived, result.Error);
        VerifyNotAdded(sessionRepository);
        VerifyNotSaved(unitOfWork);
    }

    [Fact]
    public async Task Handle_RangeOverlapsAnotherSessionOfTheCourseTeacher_ReturnsScheduleOverlap()
    {
        // 003 FR-003b: an admin scheduling is checked against the course's teacher.
        var teacherId = Guid.NewGuid();
        var course = CreateCourse(teacherId);

        var (handler, sessionRepository, unitOfWork) =
            CreateHandler(course, Guid.NewGuid(), ["Admin"]);

        sessionRepository
            .Setup(x => x.HasOverlappingSessionAsync(teacherId, StartsAt, EndsAt, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await handler.Handle(CreateCommand(course.Id), CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(CreateCourseSessionError.ScheduleOverlap, result.Error);
        VerifyNotAdded(sessionRepository);
        VerifyNotSaved(unitOfWork);
    }

    [Fact]
    public async Task Handle_Success_NotifiesStudentsOnce_BeforeSaving()
    {
        var teacherId = Guid.NewGuid();
        var course = CreateCourse(teacherId);
        var (handler, _, unitOfWork) = CreateHandler(course, teacherId, ["Teacher"]);
        var calls = new List<string>();
        notifier
            .Setup(x => x.SessionScheduledAsync(course, It.IsAny<CourseSession>(), It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("notify"))
            .Returns(Task.CompletedTask);
        unitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("save"))
            .ReturnsAsync(1);

        var result = await handler.Handle(CreateCommand(course.Id), CancellationToken.None);

        Assert.Equal(["notify", "save"], calls);
        notifier.Verify(
            x => x.SessionScheduledAsync(course, result.Session!, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static Course CreateCourse(Guid teacherId)
    {
        return Course.Create("Test course", "Description", teacherId, Now);
    }

    private static CreateCourseSessionCommand CreateCommand(Guid courseId)
    {
        return new CreateCourseSessionCommand(
            courseId,
            "Live C# session",
            "Introduction to advanced C#",
            StartsAt,
            EndsAt);
    }

    private (
        CreateCourseSessionCommandHandler Handler,
        Mock<ICourseSessionRepository> SessionRepository,
        Mock<IUnitOfWork> UnitOfWork)
        CreateHandler(
            Course? course,
            Guid? userId,
            string[] roles,
            bool isAuthenticated = true)
    {
        var currentUser = new Mock<ICurrentUser>();

        currentUser.SetupGet(x => x.IsAuthenticated)
            .Returns(isAuthenticated);

        currentUser.SetupGet(x => x.UserId)
            .Returns(userId);

        currentUser.Setup(x => x.IsInRole(It.IsAny<string>()))
            .Returns<string>(role => roles.Contains(role));

        var courseRepository = new Mock<ICourseRepository>();

        courseRepository
            .Setup(x => x.GetByIdAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);

        var sessionRepository = new Mock<ICourseSessionRepository>();

        sessionRepository
            .Setup(x => x.AddAsync(
                It.IsAny<CourseSession>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var unitOfWork = new Mock<IUnitOfWork>();

        unitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var handler = new CreateCourseSessionCommandHandler(
            currentUser.Object,
            courseRepository.Object,
            sessionRepository.Object,
            unitOfWork.Object,
            new FixedTimeProvider(Now),
            notifier.Object);

        return (handler, sessionRepository, unitOfWork);
    }

    private static void VerifyNotAdded(
        Mock<ICourseSessionRepository> repository)
    {
        repository.Verify(
            x => x.AddAsync(
                It.IsAny<CourseSession>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static void VerifySaved(Mock<IUnitOfWork> unitOfWork)
    {
        unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private void VerifyNotSaved(Mock<IUnitOfWork> unitOfWork)
    {
        notifier.VerifyNoOtherCalls();

        unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now)
        : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}

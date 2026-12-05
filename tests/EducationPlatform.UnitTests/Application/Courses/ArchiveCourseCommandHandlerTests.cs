
using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseInvitations.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.UseCases.Commands.ArchiveCourse;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.Courses.UseCases.Commands.ArchiveCourse;

public sealed class ArchiveCourseCommandHandlerTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<ICourseRepository> _courseRepository = new();
    private readonly Mock<ICourseSessionRepository> _sessionRepository = new();
    private readonly Mock<ICurrentUser> _currentUser = new();
    private readonly Mock<ICourseInvitationRepository> _invitationRepository = new();

    private readonly TimeProvider _timeProvider = new FixedTimeProvider(Now);

    private readonly ArchiveCourseCommandHandler _handler;

    public ArchiveCourseCommandHandlerTests()
    {
        _invitationRepository
            .Setup(x => x.GetPendingByCourseForUpdateAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        _sessionRepository
            .Setup(x => x.GetByCourseForUpdateAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        _handler = new ArchiveCourseCommandHandler(
            _unitOfWork.Object,
            _courseRepository.Object,
            _sessionRepository.Object,
            _currentUser.Object,
            _timeProvider,
            _invitationRepository.Object);
    }

    [Fact]
    public async Task Handle_CourseHasLiveSession_ReturnsSessionLiveAndChangesNothing()
    {
        // Arrange
        var course = CreatePublishedCourse();
        var live = CreateSession(course.Id, CourseSessionStatus.Live);
        var scheduled = CreateSession(course.Id, CourseSessionStatus.Scheduled);

        SetupAuthenticatedUser(Guid.NewGuid(), "Admin");
        SetupCourse(course);
        SetupSessions(course.Id, live, scheduled);

        // Act
        var result = await _handler.Handle(
            new ArchiveCourseCommand(course.Id),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ArchiveCourseError.SessionLive, result.Error);
        Assert.Equal(CourseStatus.Published, course.Status);
        Assert.Equal(CourseSessionStatus.Scheduled, scheduled.Status);

        VerifySaveChanges(Times.Never());
    }

    [Fact]
    public async Task Handle_CourseHasScheduledSessions_CancelsThemInTheSameSave()
    {
        // Arrange
        var course = CreatePublishedCourse();
        var scheduled = CreateSession(course.Id, CourseSessionStatus.Scheduled);
        var otherScheduled = CreateSession(course.Id, CourseSessionStatus.Scheduled);
        var completed = CreateSession(course.Id, CourseSessionStatus.Completed);
        var cancelled = CreateSession(course.Id, CourseSessionStatus.Cancelled);
        var completedUpdatedAt = completed.UpdatedAt;
        var cancelledUpdatedAt = cancelled.UpdatedAt;

        SetupAuthenticatedUser(course.TeacherId, "Teacher");
        SetupCourse(course);
        SetupSessions(course.Id, scheduled, otherScheduled, completed, cancelled);

        // Act
        var result = await _handler.Handle(
            new ArchiveCourseCommand(course.Id),
            CancellationToken.None);

        // Assert
        Assert.True(result.Succeeded);
        Assert.Equal(CourseStatus.Archived, course.Status);

        Assert.Equal(CourseSessionStatus.Cancelled, scheduled.Status);
        Assert.Equal(Now, scheduled.UpdatedAt);
        Assert.Equal(CourseSessionStatus.Cancelled, otherScheduled.Status);
        Assert.Equal(Now, otherScheduled.UpdatedAt);

        Assert.Equal(CourseSessionStatus.Completed, completed.Status);
        Assert.Equal(completedUpdatedAt, completed.UpdatedAt);
        Assert.Equal(CourseSessionStatus.Cancelled, cancelled.Status);
        Assert.Equal(cancelledUpdatedAt, cancelled.UpdatedAt);

        VerifySaveChanges(Times.Once());
    }

    [Fact]
    public async Task Handle_SessionChangedConcurrently_ReturnsConcurrentChange()
    {
        // Arrange
        var course = CreatePublishedCourse();
        var scheduled = CreateSession(course.Id, CourseSessionStatus.Scheduled);

        SetupAuthenticatedUser(Guid.NewGuid(), "Admin");
        SetupCourse(course);
        SetupSessions(course.Id, scheduled);

        _unitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConcurrencyConflictException(new Exception("conflict")));

        // Act
        var result = await _handler.Handle(
            new ArchiveCourseCommand(course.Id),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ArchiveCourseError.ConcurrentChange, result.Error);
        Assert.Null(result.Course);
    }

    [Fact]
    public async Task Handle_AdminArchivesDraftCourse_ReturnsSuccess()
    {
        // Arrange
        var course = CreateDraftCourse();

        SetupAuthenticatedUser(Guid.NewGuid(), "Admin");
        SetupCourse(course);

        // Act
        var result = await _handler.Handle(
            new ArchiveCourseCommand(course.Id),
            CancellationToken.None);

        // Assert
        Assert.True(result.Succeeded);
        Assert.Null(result.Error);
        Assert.Same(course, result.Course);
        Assert.Equal(CourseStatus.Archived, course.Status);
        Assert.Equal(Now, course.UpdatedAt);

        VerifySaveChanges(Times.Once());
    }

    [Fact]
    public async Task Handle_AdminArchivesPublishedCourse_ReturnsSuccess()
    {
        // Arrange
        var course = CreatePublishedCourse();

        SetupAuthenticatedUser(Guid.NewGuid(), "Admin");
        SetupCourse(course);

        // Act
        var result = await _handler.Handle(
            new ArchiveCourseCommand(course.Id),
            CancellationToken.None);

        // Assert
        Assert.True(result.Succeeded);
        Assert.Same(course, result.Course);
        Assert.Equal(CourseStatus.Archived, course.Status);
        Assert.Equal(Now, course.UpdatedAt);

        VerifySaveChanges(Times.Once());
    }

    [Fact]
    public async Task Handle_OwnerTeacherArchivesCourse_ReturnsSuccess()
    {
        // Arrange
        var teacherId = Guid.NewGuid();
        var course = CreatePublishedCourse(teacherId);

        SetupAuthenticatedUser(teacherId, "Teacher");
        SetupCourse(course);

        // Act
        var result = await _handler.Handle(
            new ArchiveCourseCommand(course.Id),
            CancellationToken.None);

        // Assert
        Assert.True(result.Succeeded);
        Assert.Same(course, result.Course);
        Assert.Equal(CourseStatus.Archived, course.Status);

        VerifySaveChanges(Times.Once());
    }

    [Fact]
    public async Task Handle_TeacherArchivesAnotherTeachersCourse_ReturnsForbidden()
    {
        // Arrange
        var course = CreatePublishedCourse();

        SetupAuthenticatedUser(Guid.NewGuid(), "Teacher");
        SetupCourse(course);

        // Act
        var result = await _handler.Handle(
            new ArchiveCourseCommand(course.Id),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ArchiveCourseError.Forbidden, result.Error);
        Assert.Equal(CourseStatus.Published, course.Status);

        VerifySaveChanges(Times.Never());
    }

    [Fact]
    public async Task Handle_StudentArchivesCourse_ReturnsForbidden()
    {
        // Arrange
        var course = CreateDraftCourse();

        SetupAuthenticatedUser(Guid.NewGuid(), "Student");
        SetupCourse(course);

        // Act
        var result = await _handler.Handle(
            new ArchiveCourseCommand(course.Id),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ArchiveCourseError.Forbidden, result.Error);
        Assert.Equal(CourseStatus.Draft, course.Status);

        VerifySaveChanges(Times.Never());
    }

    [Fact]
    public async Task Handle_UnauthenticatedUser_ReturnsForbidden()
    {
        // Arrange
        _currentUser
            .Setup(x => x.IsAuthenticated)
            .Returns(false);

        _currentUser
            .Setup(x => x.UserId)
            .Returns((Guid?)null);

        // Act
        var result = await _handler.Handle(
            new ArchiveCourseCommand(Guid.NewGuid()),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ArchiveCourseError.Forbidden, result.Error);

        _courseRepository.Verify(
            x => x.GetByIdAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never());

        VerifySaveChanges(Times.Never());
    }

    [Fact]
    public async Task Handle_AuthenticatedUserWithoutUserId_ReturnsForbidden()
    {
        // Arrange
        _currentUser
            .Setup(x => x.IsAuthenticated)
            .Returns(true);

        _currentUser
            .Setup(x => x.UserId)
            .Returns((Guid?)null);

        // Act
        var result = await _handler.Handle(
            new ArchiveCourseCommand(Guid.NewGuid()),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ArchiveCourseError.Forbidden, result.Error);

        _courseRepository.Verify(
            x => x.GetByIdAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never());

        VerifySaveChanges(Times.Never());
    }

    [Fact]
    public async Task Handle_CourseDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        SetupAuthenticatedUser(Guid.NewGuid(), "Admin");

        _courseRepository
            .Setup(x => x.GetByIdAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Course?)null);

        // Act
        var result = await _handler.Handle(
            new ArchiveCourseCommand(Guid.NewGuid()),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ArchiveCourseError.NotFound, result.Error);

        VerifySaveChanges(Times.Never());
    }

    [Fact]
    public async Task Handle_AlreadyArchivedCourse_ReturnsInvalidStatus()
    {
        // Arrange
        var course = CreateDraftCourse();
        course.Archive(Now.AddMinutes(-1));

        SetupAuthenticatedUser(course.TeacherId, "Teacher");
        SetupCourse(course);

        // Act
        var result = await _handler.Handle(
            new ArchiveCourseCommand(course.Id),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ArchiveCourseError.InvalidStatus, result.Error);
        Assert.Equal(CourseStatus.Archived, course.Status);
        Assert.Equal(Now.AddMinutes(-1), course.UpdatedAt);

        VerifySaveChanges(Times.Never());
    }

    // 008 research R5: Pending invitations are revoked in the same save.
    [Fact]
    public async Task Handle_PendingInvitations_AreRevokedBeforeTheSave()
    {
        var teacherId = Guid.NewGuid();
        var course = CreatePublishedCourse(teacherId);
        var invitations = new[]
        {
            CourseInvitation.CreateForStudent(course.Id, teacherId, Guid.NewGuid(), new string('a', 64), DateTimeOffset.UnixEpoch),
            CourseInvitation.CreateForEmail(course.Id, teacherId, "ana@example.com", new string('b', 64), DateTimeOffset.UnixEpoch)
        };
        _invitationRepository
            .Setup(x => x.GetPendingByCourseForUpdateAsync(course.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(invitations);
        var revokedAtSave = 0;
        _unitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Callback(() => revokedAtSave = invitations.Count(i => i.Status == InvitationStatus.Revoked))
            .ReturnsAsync(1);
        SetupAuthenticatedUser(teacherId, "Teacher");
        SetupCourse(course);

        var result = await _handler.Handle(new ArchiveCourseCommand(course.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(2, revokedAtSave);
        Assert.All(invitations, i => Assert.Equal(_timeProvider.GetUtcNow(), i.RespondedAt));
        VerifySaveChanges(Times.Once());
    }

    [Fact]
    public async Task Handle_NoPendingInvitations_ChangesNothingElse()
    {
        var teacherId = Guid.NewGuid();
        var course = CreatePublishedCourse(teacherId);
        _invitationRepository
            .Setup(x => x.GetPendingByCourseForUpdateAsync(course.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        SetupAuthenticatedUser(teacherId, "Teacher");
        SetupCourse(course);

        var result = await _handler.Handle(new ArchiveCourseCommand(course.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
        VerifySaveChanges(Times.Once());
    }

    [Fact]
    public async Task Handle_Refused_DoesNotTouchInvitations()
    {
        var course = CreatePublishedCourse();
        SetupAuthenticatedUser(Guid.NewGuid(), "Student");
        SetupCourse(course);

        await _handler.Handle(new ArchiveCourseCommand(course.Id), CancellationToken.None);

        _invitationRepository.Verify(
            x => x.GetPendingByCourseForUpdateAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static Course CreateDraftCourse(Guid? teacherId = null)
    {
        return Course.Create(
            "Test Course",
            "Test Description",
            teacherId ?? Guid.NewGuid(),
            Now.AddDays(-1));
    }

    private static Course CreatePublishedCourse(Guid? teacherId = null)
    {
        var course = CreateDraftCourse(teacherId);
        course.Publish(Now.AddHours(-1));

        return course;
    }

    private void SetupAuthenticatedUser(Guid userId, string role)
    {
        _currentUser
            .Setup(x => x.IsAuthenticated)
            .Returns(true);

        _currentUser
            .Setup(x => x.UserId)
            .Returns(userId);

        _currentUser
            .Setup(x => x.IsInRole(role))
            .Returns(true);
    }

    private void SetupCourse(Course course)
    {
        _courseRepository
            .Setup(x => x.GetByIdAsync(
                course.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);
    }

    private static CourseSession CreateSession(
        Guid courseId,
        CourseSessionStatus status)
    {
        var session = CourseSession.Create(
            courseId,
            "Session",
            null,
            Now.AddDays(1),
            Now.AddDays(1).AddHours(1),
            Now.AddDays(-2));

        switch (status)
        {
            case CourseSessionStatus.Live:
                session.Start(Now.AddMinutes(-30));
                break;

            case CourseSessionStatus.Completed:
                session.Start(Now.AddHours(-2));
                session.Complete(Now.AddHours(-1));
                break;

            case CourseSessionStatus.Cancelled:
                session.Cancel(Now.AddHours(-1));
                break;
        }

        return session;
    }

    private void SetupSessions(Guid courseId, params CourseSession[] sessions)
    {
        _sessionRepository
            .Setup(x => x.GetByCourseForUpdateAsync(
                courseId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(sessions);
    }

    private void VerifySaveChanges(Times times)
    {
        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            times);
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow)
        : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}

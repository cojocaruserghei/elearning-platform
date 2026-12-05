using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseInvitations.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.UseCases.Commands.UnpublishCourse;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.Courses;

public sealed class UnpublishCourseCommandHandlerTests
{
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<ICourseRepository> _courseRepository = new();
    private readonly Mock<ICurrentUser> _currentUser = new();
    private readonly Mock<ICourseInvitationRepository> _invitationRepository = new();

    private readonly TimeProvider _timeProvider =
        new FixedTimeProvider(
            new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero));

    private readonly UnpublishCourseCommandHandler _handler;

    public UnpublishCourseCommandHandlerTests()
    {
        _invitationRepository
            .Setup(x => x.GetPendingByCourseForUpdateAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        _handler = new UnpublishCourseCommandHandler(
            _unitOfWork.Object,
            _courseRepository.Object,
            _currentUser.Object,
            _timeProvider,
            _invitationRepository.Object);
    }

    [Fact]
    public async Task Handle_AdminUnpublishesPublishedCourse_ReturnsSuccess()
    {
        // Arrange
        var course = CreatePublishedCourse();

        SetupAuthenticatedUser(
            Guid.NewGuid(),
            "Admin");

        SetupCourse(course);

        // Act
        var result = await _handler.Handle(
            new UnpublishCourseCommand(course.Id),
            CancellationToken.None);

        // Assert
        Assert.True(result.Succeeded);
        Assert.Null(result.Error);
        Assert.Same(course, result.Course);
        Assert.Equal(CourseStatus.Draft, course.Status);
        Assert.Equal(_timeProvider.GetUtcNow(), course.UpdatedAt);

        VerifySaveChanges(Times.Once());
    }

    [Fact]
    public async Task Handle_OwnerTeacherUnpublishesPublishedCourse_ReturnsSuccess()
    {
        // Arrange
        var teacherId = Guid.NewGuid();
        var course = CreatePublishedCourse(teacherId);

        SetupAuthenticatedUser(teacherId, "Teacher");
        SetupCourse(course);

        // Act
        var result = await _handler.Handle(
            new UnpublishCourseCommand(course.Id),
            CancellationToken.None);

        // Assert
        Assert.True(result.Succeeded);
        Assert.Same(course, result.Course);
        Assert.Equal(CourseStatus.Draft, course.Status);

        VerifySaveChanges(Times.Once());
    }

    [Fact]
    public async Task Handle_TeacherUnpublishesAnotherTeachersCourse_ReturnsForbidden()
    {
        // Arrange
        var course = CreatePublishedCourse();

        SetupAuthenticatedUser(Guid.NewGuid(), "Teacher");
        SetupCourse(course);

        // Act
        var result = await _handler.Handle(
            new UnpublishCourseCommand(course.Id),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(UnpublishCourseError.Forbidden, result.Error);
        Assert.Equal(CourseStatus.Published, course.Status);

        VerifySaveChanges(Times.Never());
    }

    [Fact]
    public async Task Handle_StudentUnpublishesCourse_ReturnsForbidden()
    {
        // Arrange
        var course = CreatePublishedCourse();

        SetupAuthenticatedUser(Guid.NewGuid(), "Student");
        SetupCourse(course);

        // Act
        var result = await _handler.Handle(
            new UnpublishCourseCommand(course.Id),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(UnpublishCourseError.Forbidden, result.Error);
        Assert.Equal(CourseStatus.Published, course.Status);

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
            new UnpublishCourseCommand(Guid.NewGuid()),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(UnpublishCourseError.Forbidden, result.Error);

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
            new UnpublishCourseCommand(Guid.NewGuid()),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(UnpublishCourseError.Forbidden, result.Error);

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
            new UnpublishCourseCommand(Guid.NewGuid()),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(UnpublishCourseError.NotFound, result.Error);

        VerifySaveChanges(Times.Never());
    }

    [Fact]
    public async Task Handle_DraftCourse_ReturnsInvalidStatus()
    {
        // Arrange
        var course = CreateDraftCourse();

        SetupAuthenticatedUser(course.TeacherId, "Teacher");
        SetupCourse(course);

        // Act
        var result = await _handler.Handle(
            new UnpublishCourseCommand(course.Id),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(UnpublishCourseError.InvalidStatus, result.Error);
        Assert.Equal(CourseStatus.Draft, course.Status);

        VerifySaveChanges(Times.Never());
    }

    [Fact]
    public async Task Handle_ArchivedCourse_ReturnsInvalidStatus()
    {
        // Arrange
        var course = CreatePublishedCourse();
        course.Archive(_timeProvider.GetUtcNow());

        SetupAuthenticatedUser(course.TeacherId, "Teacher");
        SetupCourse(course);

        // Act
        var result = await _handler.Handle(
            new UnpublishCourseCommand(course.Id),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(UnpublishCourseError.InvalidStatus, result.Error);
        Assert.Equal(CourseStatus.Archived, course.Status);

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

        var result = await _handler.Handle(new UnpublishCourseCommand(course.Id), CancellationToken.None);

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

        var result = await _handler.Handle(new UnpublishCourseCommand(course.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
        VerifySaveChanges(Times.Once());
    }

    [Fact]
    public async Task Handle_Refused_DoesNotTouchInvitations()
    {
        var course = CreatePublishedCourse();
        SetupAuthenticatedUser(Guid.NewGuid(), "Student");
        SetupCourse(course);

        await _handler.Handle(new UnpublishCourseCommand(course.Id), CancellationToken.None);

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
            DateTimeOffset.UtcNow);
    }

    private Course CreatePublishedCourse(Guid? teacherId = null)
    {
        var course = CreateDraftCourse(teacherId);
        course.Publish(_timeProvider.GetUtcNow());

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

    private void VerifySaveChanges(Times times)
    {
        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            times);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now)
        : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}

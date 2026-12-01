
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.UseCases.Commands.ArchiveCourse;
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
    private readonly Mock<ICurrentUser> _currentUser = new();

    private readonly TimeProvider _timeProvider = new FixedTimeProvider(Now);

    private readonly ArchiveCourseCommandHandler _handler;

    public ArchiveCourseCommandHandlerTests()
    {
        _handler = new ArchiveCourseCommandHandler(
            _unitOfWork.Object,
            _courseRepository.Object,
            _currentUser.Object,
            _timeProvider);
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

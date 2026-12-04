using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.UseCases.Commands.RestoreCourse;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.Courses;

public sealed class RestoreCourseCommandHandlerTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<ICourseRepository> _courseRepository = new();
    private readonly Mock<ICurrentUser> _currentUser = new();

    private readonly RestoreCourseCommandHandler _handler;

    public RestoreCourseCommandHandlerTests()
    {
        _handler = new RestoreCourseCommandHandler(
            _unitOfWork.Object,
            _courseRepository.Object,
            _currentUser.Object,
            new FixedTimeProvider(Now));
    }

    [Fact]
    public async Task Handle_AdminRestoresArchivedCourse_ReturnsDraftCourse()
    {
        // Arrange
        var course = CreateArchivedCourse();

        SetupAuthenticatedUser(Guid.NewGuid(), "Admin");
        SetupCourse(course);

        // Act
        var result = await _handler.Handle(
            new RestoreCourseCommand(course.Id),
            CancellationToken.None);

        // Assert
        Assert.True(result.Succeeded);
        Assert.Null(result.Error);
        Assert.Same(course, result.Course);
        Assert.Equal(CourseStatus.Draft, course.Status);
        Assert.Equal(Now, course.UpdatedAt);

        VerifySaveChanges(Times.Once());
    }

    [Fact]
    public async Task Handle_OwnerTeacherRestoresCourse_ReturnsForbidden()
    {
        // Arrange
        var teacherId = Guid.NewGuid();
        var course = CreateArchivedCourse(teacherId);

        SetupAuthenticatedUser(teacherId, "Teacher");
        SetupCourse(course);

        // Act
        var result = await _handler.Handle(
            new RestoreCourseCommand(course.Id),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(RestoreCourseError.Forbidden, result.Error);
        Assert.Equal(CourseStatus.Archived, course.Status);

        VerifySaveChanges(Times.Never());
    }

    [Fact]
    public async Task Handle_UnauthenticatedUser_ReturnsForbidden()
    {
        // Arrange
        _currentUser.Setup(x => x.IsAuthenticated).Returns(false);
        _currentUser.Setup(x => x.UserId).Returns((Guid?)null);

        // Act
        var result = await _handler.Handle(
            new RestoreCourseCommand(Guid.NewGuid()),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(RestoreCourseError.Forbidden, result.Error);

        _courseRepository.Verify(
            x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never());

        VerifySaveChanges(Times.Never());
    }

    [Fact]
    public async Task Handle_CourseDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        SetupAuthenticatedUser(Guid.NewGuid(), "Admin");

        _courseRepository
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Course?)null);

        // Act
        var result = await _handler.Handle(
            new RestoreCourseCommand(Guid.NewGuid()),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(RestoreCourseError.NotFound, result.Error);

        VerifySaveChanges(Times.Never());
    }

    [Theory]
    [InlineData(CourseStatus.Draft)]
    [InlineData(CourseStatus.Published)]
    public async Task Handle_CourseIsNotArchived_ReturnsInvalidStatus(CourseStatus status)
    {
        // Arrange
        var course = Course.Create("Test Course", null, Guid.NewGuid(), Now.AddDays(-1));

        if (status == CourseStatus.Published)
        {
            course.Publish(Now.AddHours(-1));
        }

        var updatedAt = course.UpdatedAt;

        SetupAuthenticatedUser(Guid.NewGuid(), "Admin");
        SetupCourse(course);

        // Act
        var result = await _handler.Handle(
            new RestoreCourseCommand(course.Id),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(RestoreCourseError.InvalidStatus, result.Error);
        Assert.Equal(status, course.Status);
        Assert.Equal(updatedAt, course.UpdatedAt);

        VerifySaveChanges(Times.Never());
    }

    private static Course CreateArchivedCourse(Guid? teacherId = null)
    {
        var course = Course.Create(
            "Test Course",
            "Test Description",
            teacherId ?? Guid.NewGuid(),
            Now.AddDays(-1));

        course.Archive(Now.AddHours(-1));

        return course;
    }

    private void SetupAuthenticatedUser(Guid userId, string role)
    {
        _currentUser.Setup(x => x.IsAuthenticated).Returns(true);
        _currentUser.Setup(x => x.UserId).Returns(userId);
        _currentUser.Setup(x => x.IsInRole(role)).Returns(true);
    }

    private void SetupCourse(Course course)
    {
        _courseRepository
            .Setup(x => x.GetByIdAsync(course.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);
    }

    private void VerifySaveChanges(Times times)
    {
        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            times);
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}

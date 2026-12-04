using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.UseCases.Commands.ReassignCourseTeacher;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.Courses;

public sealed class ReassignCourseTeacherCommandHandlerTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<ICourseRepository> _courseRepository = new();
    private readonly Mock<ITeacherValidator> _teacherValidator = new();
    private readonly Mock<ICurrentUser> _currentUser = new();

    private readonly ReassignCourseTeacherCommandHandler _handler;

    public ReassignCourseTeacherCommandHandlerTests()
    {
        _handler = new ReassignCourseTeacherCommandHandler(
            _unitOfWork.Object,
            _courseRepository.Object,
            _teacherValidator.Object,
            _currentUser.Object,
            new FixedTimeProvider(Now));
    }

    [Theory]
    [InlineData(CourseStatus.Draft)]
    [InlineData(CourseStatus.Published)]
    public async Task Handle_AdminReassignsToActiveTeacher_ChangesTeacher(CourseStatus status)
    {
        // Arrange
        var course = CreateCourse(status);
        var newTeacherId = Guid.NewGuid();

        SetupAuthenticatedUser("Admin");
        SetupCourse(course);
        SetupTeacher(newTeacherId, isActiveTeacher: true);

        // Act
        var result = await _handler.Handle(
            new ReassignCourseTeacherCommand(course.Id, newTeacherId),
            CancellationToken.None);

        // Assert
        Assert.True(result.Succeeded);
        Assert.Null(result.Error);
        Assert.Same(course, result.Course);
        Assert.Equal(newTeacherId, course.TeacherId);
        Assert.Equal(Now, course.UpdatedAt);
        Assert.Equal(status, course.Status);

        VerifySaveChanges(Times.Once());
    }

    [Fact]
    public async Task Handle_Teacher_ReturnsForbiddenEvenForOwnCourse()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var course = Course.Create("Test Course", null, userId, Now.AddDays(-1));

        SetupAuthenticatedUser("Teacher", userId);
        SetupCourse(course);

        // Act
        var result = await _handler.Handle(
            new ReassignCourseTeacherCommand(course.Id, Guid.NewGuid()),
            CancellationToken.None);

        // Assert
        AssertFailedWithoutChange(result, ReassignCourseTeacherError.Forbidden, course, userId);

        _courseRepository.Verify(
            x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never());
    }

    [Fact]
    public async Task Handle_UnauthenticatedUser_ReturnsForbidden()
    {
        // Arrange
        _currentUser.Setup(x => x.IsAuthenticated).Returns(false);
        _currentUser.Setup(x => x.UserId).Returns((Guid?)null);

        // Act
        var result = await _handler.Handle(
            new ReassignCourseTeacherCommand(Guid.NewGuid(), Guid.NewGuid()),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ReassignCourseTeacherError.Forbidden, result.Error);
        VerifySaveChanges(Times.Never());
    }

    [Fact]
    public async Task Handle_CourseDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        SetupAuthenticatedUser("Admin");

        _courseRepository
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Course?)null);

        // Act
        var result = await _handler.Handle(
            new ReassignCourseTeacherCommand(Guid.NewGuid(), Guid.NewGuid()),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(ReassignCourseTeacherError.NotFound, result.Error);
        VerifySaveChanges(Times.Never());
    }

    [Fact]
    public async Task Handle_ArchivedCourse_ReturnsArchived()
    {
        // Arrange
        var course = CreateCourse(CourseStatus.Archived);
        var originalTeacherId = course.TeacherId;
        var newTeacherId = Guid.NewGuid();

        SetupAuthenticatedUser("Admin");
        SetupCourse(course);
        SetupTeacher(newTeacherId, isActiveTeacher: true);

        // Act
        var result = await _handler.Handle(
            new ReassignCourseTeacherCommand(course.Id, newTeacherId),
            CancellationToken.None);

        // Assert
        AssertFailedWithoutChange(result, ReassignCourseTeacherError.Archived, course, originalTeacherId);
    }

    [Fact]
    public async Task Handle_InvalidTeacher_ReturnsInvalidTeacher()
    {
        // Arrange
        var course = CreateCourse(CourseStatus.Published);
        var originalTeacherId = course.TeacherId;
        var newTeacherId = Guid.NewGuid();

        SetupAuthenticatedUser("Admin");
        SetupCourse(course);
        SetupTeacher(newTeacherId, isActiveTeacher: false);

        // Act
        var result = await _handler.Handle(
            new ReassignCourseTeacherCommand(course.Id, newTeacherId),
            CancellationToken.None);

        // Assert
        AssertFailedWithoutChange(result, ReassignCourseTeacherError.InvalidTeacher, course, originalTeacherId);
    }

    private static Course CreateCourse(CourseStatus status)
    {
        var course = Course.Create("Test Course", null, Guid.NewGuid(), Now.AddDays(-1));

        if (status == CourseStatus.Published)
        {
            course.Publish(Now.AddHours(-1));
        }
        else if (status == CourseStatus.Archived)
        {
            course.Archive(Now.AddHours(-1));
        }

        return course;
    }

    private void AssertFailedWithoutChange(
        ReassignCourseTeacherResult result,
        ReassignCourseTeacherError expectedError,
        Course course,
        Guid expectedTeacherId)
    {
        Assert.False(result.Succeeded);
        Assert.Equal(expectedError, result.Error);
        Assert.Equal(expectedTeacherId, course.TeacherId);
        Assert.NotEqual(Now, course.UpdatedAt);

        VerifySaveChanges(Times.Never());
    }

    private void SetupAuthenticatedUser(string role, Guid? userId = null)
    {
        _currentUser.Setup(x => x.IsAuthenticated).Returns(true);
        _currentUser.Setup(x => x.UserId).Returns(userId ?? Guid.NewGuid());
        _currentUser.Setup(x => x.IsInRole(role)).Returns(true);
    }

    private void SetupCourse(Course course)
    {
        _courseRepository
            .Setup(x => x.GetByIdAsync(course.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);
    }

    private void SetupTeacher(Guid teacherId, bool isActiveTeacher)
    {
        _teacherValidator
            .Setup(x => x.IsActiveTeacherAsync(teacherId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(isActiveTeacher);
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

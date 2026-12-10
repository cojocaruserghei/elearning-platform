using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Models;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.UseCases.Commands.ReassignCourseTeacher;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.Notifications.Interfaces;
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
    private readonly Mock<ICourseSessionRepository> _sessions = new();
    private readonly Mock<ICourseTeacherChangeRepository> _changes = new();
    private readonly Mock<IUserProfileRepository> _profiles = new();
    private readonly Mock<ICourseTeacherNotifier> _notifier = new();
    private readonly List<CourseTeacherChange> _addedChanges = [];

    private readonly ReassignCourseTeacherCommandHandler _handler;

    public ReassignCourseTeacherCommandHandlerTests()
    {
        _sessions
            .Setup(x => x.GetByCourseAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        _changes
            .Setup(x => x.AddAsync(It.IsAny<CourseTeacherChange>(), It.IsAny<CancellationToken>()))
            .Callback<CourseTeacherChange, CancellationToken>((change, _) => _addedChanges.Add(change))
            .Returns(Task.CompletedTask);

        _profiles
            .Setup(x => x.GetSummaryAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserSummary("New Teacher", true));

        _handler = new ReassignCourseTeacherCommandHandler(
            _unitOfWork.Object,
            _courseRepository.Object,
            _sessions.Object,
            _changes.Object,
            _teacherValidator.Object,
            _profiles.Object,
            _notifier.Object,
            _currentUser.Object,
            new FixedTimeProvider(Now));
    }

    [Fact]
    public async Task Handle_Success_RecordsTheChangeAndNotifiesBothTeachersOnce()
    {
        // Arrange
        var course = CreateCourse(CourseStatus.Published);
        var previousTeacherId = course.TeacherId;
        var newTeacherId = Guid.NewGuid();
        var adminId = Guid.NewGuid();

        SetupAuthenticatedUser("Admin", adminId);
        SetupCourse(course);
        SetupTeacher(newTeacherId, isActiveTeacher: true);

        // Act
        var result = await _handler.Handle(
            new ReassignCourseTeacherCommand(course.Id, newTeacherId),
            CancellationToken.None);

        // Assert
        Assert.True(result.Succeeded);
        Assert.Equal("New Teacher", result.TeacherDisplayName);

        var change = Assert.Single(_addedChanges);
        Assert.Equal(course.Id, change.CourseId);
        Assert.Equal(adminId, change.ChangedByUserId);
        Assert.Equal(previousTeacherId, change.PreviousTeacherId);
        Assert.Equal(newTeacherId, change.NewTeacherId);
        Assert.Equal(Now, change.ChangedAt);

        _notifier.Verify(
            x => x.TeacherChangedAsync(course, previousTeacherId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_SameTeacher_ReturnsSameTeacher()
    {
        // Arrange
        var course = CreateCourse(CourseStatus.Published);
        var originalTeacherId = course.TeacherId;

        SetupAuthenticatedUser("Admin");
        SetupCourse(course);
        SetupTeacher(originalTeacherId, isActiveTeacher: true);

        // Act
        var result = await _handler.Handle(
            new ReassignCourseTeacherCommand(course.Id, originalTeacherId),
            CancellationToken.None);

        // Assert
        AssertFailedWithoutChange(result, ReassignCourseTeacherError.SameTeacher, course, originalTeacherId);
    }

    [Fact]
    public async Task Handle_SessionLive_ReturnsSessionLive()
    {
        // Arrange
        var course = CreateCourse(CourseStatus.Published);
        var originalTeacherId = course.TeacherId;
        var newTeacherId = Guid.NewGuid();

        var live = CourseSession.Create(course.Id, "Week 1", null, Now.AddMinutes(-10), Now.AddMinutes(50), Now.AddDays(-2));
        live.Start(Now.AddMinutes(-10));

        _sessions
            .Setup(x => x.GetByCourseAsync(course.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync([live]);

        SetupAuthenticatedUser("Admin");
        SetupCourse(course);
        SetupTeacher(newTeacherId, isActiveTeacher: true);

        // Act
        var result = await _handler.Handle(
            new ReassignCourseTeacherCommand(course.Id, newTeacherId),
            CancellationToken.None);

        // Assert
        AssertFailedWithoutChange(result, ReassignCourseTeacherError.SessionLive, course, originalTeacherId);
    }

    [Fact]
    public async Task Handle_ConcurrencyConflictOnFirstSave_RetriesAndKeepsOneChange()
    {
        // Arrange
        var course = CreateCourse(CourseStatus.Draft);
        var previousTeacherId = course.TeacherId;
        var newTeacherId = Guid.NewGuid();
        var saves = 0;

        _unitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(() => ++saves == 1
                ? throw new ConcurrencyConflictException(new InvalidOperationException("conflict"))
                : Task.FromResult(1));

        _unitOfWork
            .Setup(x => x.DiscardChanges())
            .Callback(() =>
            {
                _addedChanges.Clear();
                course = CreateCourseWithTeacher(course.Id, previousTeacherId);
                SetupCourse(course);
            });

        SetupAuthenticatedUser("Admin");
        SetupCourse(course);
        SetupTeacher(newTeacherId, isActiveTeacher: true);

        // Act
        var result = await _handler.Handle(
            new ReassignCourseTeacherCommand(course.Id, newTeacherId),
            CancellationToken.None);

        // Assert
        Assert.True(result.Succeeded);
        Assert.Single(_addedChanges);
        _unitOfWork.Verify(x => x.DiscardChanges(), Times.Once);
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
        Assert.Empty(_addedChanges);

        _notifier.Verify(
            x => x.TeacherChangedAsync(It.IsAny<Course>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);

        VerifySaveChanges(Times.Never());
    }

    private static Course CreateCourseWithTeacher(Guid courseId, Guid teacherId)
    {
        var course = Course.Create("Test Course", null, teacherId, Now.AddDays(-1));
        typeof(Course).GetProperty(nameof(Course.Id))!.SetValue(course, courseId);
        return course;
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

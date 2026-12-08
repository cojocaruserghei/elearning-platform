using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.Common.Storage;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Materials.Jobs;
using EducationPlatform.Application.Courses.UseCases.Commands.DeleteCourse;
using EducationPlatform.Domain.Entities;
using Moq;

namespace EducationPlatform.UnitTests.Application.Courses;

public sealed class DeleteCourseCommandHandlerTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<ICourseRepository> _courseRepository = new();
    private readonly Mock<ICurrentUser> _currentUser = new();
    private readonly Mock<IJobScheduler> _jobScheduler = new();

    private readonly DeleteCourseCommandHandler _handler;

    public DeleteCourseCommandHandlerTests()
    {
        _handler = new DeleteCourseCommandHandler(
            _unitOfWork.Object,
            _courseRepository.Object,
            _currentUser.Object,
            _jobScheduler.Object);
    }

    [Fact]
    public async Task Handle_OwnerTeacherDeletesEmptyDraft_RemovesCourse()
    {
        // Arrange
        var teacherId = Guid.NewGuid();
        var course = CreateDraftCourse(teacherId);

        SetupAuthenticatedUser(teacherId, "Teacher");
        SetupCourse(course, hasContent: false);

        // Act
        var result = await _handler.Handle(
            new DeleteCourseCommand(course.Id),
            CancellationToken.None);

        // Assert
        Assert.True(result.Succeeded);
        Assert.Null(result.Error);

        _courseRepository.Verify(x => x.Remove(course), Times.Once());
        VerifySaveChanges(Times.Once());
        _jobScheduler.Verify(
            x => x.Enqueue(new DeleteStoredFolderJob(StorageKeys.CourseCoversPrefix(course.Id))),
            Times.Once());
    }

    [Fact]
    public async Task Handle_AdminDeletesEmptyDraft_RemovesCourse()
    {
        // Arrange
        var course = CreateDraftCourse();

        SetupAuthenticatedUser(Guid.NewGuid(), "Admin");
        SetupCourse(course, hasContent: false);

        // Act
        var result = await _handler.Handle(
            new DeleteCourseCommand(course.Id),
            CancellationToken.None);

        // Assert
        Assert.True(result.Succeeded);

        _courseRepository.Verify(x => x.Remove(course), Times.Once());
        VerifySaveChanges(Times.Once());
    }

    [Fact]
    public async Task Handle_PublishedCourse_ReturnsInvalidStatus()
    {
        // Arrange
        var course = CreateDraftCourse();
        course.Publish(Now);

        SetupAuthenticatedUser(Guid.NewGuid(), "Admin");
        SetupCourse(course, hasContent: false);

        // Act
        var result = await _handler.Handle(
            new DeleteCourseCommand(course.Id),
            CancellationToken.None);

        // Assert
        AssertFailedWithoutRemoving(result, DeleteCourseError.InvalidStatus);
    }

    [Fact]
    public async Task Handle_ArchivedCourse_ReturnsInvalidStatus()
    {
        // Arrange
        var course = CreateDraftCourse();
        course.Archive(Now);

        SetupAuthenticatedUser(Guid.NewGuid(), "Admin");
        SetupCourse(course, hasContent: false);

        // Act
        var result = await _handler.Handle(
            new DeleteCourseCommand(course.Id),
            CancellationToken.None);

        // Assert
        AssertFailedWithoutRemoving(result, DeleteCourseError.InvalidStatus);
    }

    [Fact]
    public async Task Handle_DraftWithContent_ReturnsHasContent()
    {
        // Arrange
        var course = CreateDraftCourse();

        SetupAuthenticatedUser(Guid.NewGuid(), "Admin");
        SetupCourse(course, hasContent: true);

        // Act
        var result = await _handler.Handle(
            new DeleteCourseCommand(course.Id),
            CancellationToken.None);

        // Assert
        AssertFailedWithoutRemoving(result, DeleteCourseError.HasContent);
    }

    [Fact]
    public async Task Handle_AnotherTeachersCourse_ReturnsForbidden()
    {
        // Arrange
        var course = CreateDraftCourse();

        SetupAuthenticatedUser(Guid.NewGuid(), "Teacher");
        SetupCourse(course, hasContent: false);

        // Act
        var result = await _handler.Handle(
            new DeleteCourseCommand(course.Id),
            CancellationToken.None);

        // Assert
        AssertFailedWithoutRemoving(result, DeleteCourseError.Forbidden);
    }

    [Fact]
    public async Task Handle_UnauthenticatedUser_ReturnsForbidden()
    {
        // Arrange
        _currentUser.Setup(x => x.IsAuthenticated).Returns(false);
        _currentUser.Setup(x => x.UserId).Returns((Guid?)null);

        // Act
        var result = await _handler.Handle(
            new DeleteCourseCommand(Guid.NewGuid()),
            CancellationToken.None);

        // Assert
        AssertFailedWithoutRemoving(result, DeleteCourseError.Forbidden);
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
            new DeleteCourseCommand(Guid.NewGuid()),
            CancellationToken.None);

        // Assert
        AssertFailedWithoutRemoving(result, DeleteCourseError.NotFound);
    }

    private static Course CreateDraftCourse(Guid? teacherId = null)
    {
        return Course.Create(
            "Test Course",
            null,
            teacherId ?? Guid.NewGuid(),
            Now.AddDays(-1));
    }

    private void AssertFailedWithoutRemoving(
        DeleteCourseResult result,
        DeleteCourseError expectedError)
    {
        Assert.False(result.Succeeded);
        Assert.Equal(expectedError, result.Error);

        _courseRepository.Verify(x => x.Remove(It.IsAny<Course>()), Times.Never());
        VerifySaveChanges(Times.Never());
    }

    private void SetupAuthenticatedUser(Guid userId, string role)
    {
        _currentUser.Setup(x => x.IsAuthenticated).Returns(true);
        _currentUser.Setup(x => x.UserId).Returns(userId);
        _currentUser.Setup(x => x.IsInRole(role)).Returns(true);
    }

    private void SetupCourse(Course course, bool hasContent)
    {
        _courseRepository
            .Setup(x => x.GetByIdAsync(course.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);

        _courseRepository
            .Setup(x => x.HasContentAsync(course.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(hasContent);
    }

    private void VerifySaveChanges(Times times)
    {
        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            times);
    }
}

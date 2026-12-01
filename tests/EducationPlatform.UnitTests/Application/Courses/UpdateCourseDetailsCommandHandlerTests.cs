
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.UseCases.Commands.UpdateCourseDetails;
using EducationPlatform.Domain.Entities;
using Moq;

namespace EducationPlatform.UnitTests.Application.Courses;

public class UpdateCourseDetailsCommandHandlerTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Handle_WhenAdminUpdatesCourse_ShouldSucceed()
    {
        // Arrange
        var course = CreateCourse();
        var currentUser = CreateCurrentUser(["Admin"]);
        var (handler, unitOfWork) = CreateHandler(currentUser, course);

        var command = new UpdateCourseDetailsCommand(
            course.Id,
            "Updated title",
            "Updated description");

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.Succeeded);
        Assert.NotNull(result.Course);
        Assert.Equal("Updated title", result.Course.Title);
        Assert.Equal("Updated description", result.Course.Description);
        Assert.Equal(course.TeacherId, result.Course.TeacherId);
        Assert.Equal(Now, result.Course.UpdatedAt);
        unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WhenTeacherUpdatesOwnCourse_ShouldSucceed()
    {
        // Arrange
        var teacherId = Guid.NewGuid();
        var course = CreateCourse(teacherId);
        var currentUser = CreateCurrentUser(["Teacher"], teacherId);
        var (handler, unitOfWork) = CreateHandler(currentUser, course);

        // Act
        var result = await handler.Handle(
            new UpdateCourseDetailsCommand(
                course.Id,
                "Updated by teacher",
                null),
            CancellationToken.None);

        // Assert
        Assert.True(result.Succeeded);
        Assert.Equal("Updated by teacher", result.Course!.Title);
        Assert.Null(result.Course.Description);
        unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WhenTeacherUpdatesAnotherTeachersCourse_ShouldFail()
    {
        // Arrange
        var course = CreateCourse(Guid.NewGuid());
        var currentUser = CreateCurrentUser(["Teacher"]);
        var (handler, unitOfWork) = CreateHandler(currentUser, course);

        // Act
        var result = await handler.Handle(
            new UpdateCourseDetailsCommand(course.Id, "New title", null),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(
            "You are not authorized to update this course.",
            result.Error);
        unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_WhenStudentAttemptsUpdate_ShouldFail()
    {
        // Arrange
        var course = CreateCourse();
        var currentUser = CreateCurrentUser(["Student"]);
        var (handler, unitOfWork) = CreateHandler(currentUser, course);

        // Act
        var result = await handler.Handle(
            new UpdateCourseDetailsCommand(course.Id, "New title", null),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_WhenUserIsNotAuthenticated_ShouldFail()
    {
        // Arrange
        var course = CreateCourse();
        var currentUser = CreateCurrentUser(
            ["Admin"],
            isAuthenticated: false);
        var (handler, unitOfWork) = CreateHandler(currentUser, course);

        // Act
        var result = await handler.Handle(
            new UpdateCourseDetailsCommand(course.Id, "New title", null),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal("Authentication is required.", result.Error);
        unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_WhenCourseDoesNotExist_ShouldFail()
    {
        // Arrange
        var currentUser = CreateCurrentUser(["Admin"]);
        var (handler, unitOfWork) = CreateHandler(currentUser, null);

        // Act
        var result = await handler.Handle(
            new UpdateCourseDetailsCommand(Guid.NewGuid(), "New title", null),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal("Course was not found.", result.Error);
        unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_WhenCourseIsArchived_ShouldFail()
    {
        // Arrange
        var course = CreateCourse();
        course.Archive(Now);

        var currentUser = CreateCurrentUser(["Admin"]);
        var (handler, unitOfWork) = CreateHandler(currentUser, course);

        // Act
        var result = await handler.Handle(
            new UpdateCourseDetailsCommand(course.Id, "New title", null),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(
            "Archived courses cannot be modified.",
            result.Error);
        unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static Course CreateCourse(Guid? teacherId = null)
    {
        return Course.Create(
            "Original title",
            "Original description",
            teacherId ?? Guid.NewGuid(),
            Now);
    }

    private static Mock<ICurrentUser> CreateCurrentUser(
        IReadOnlyCollection<string> roles,
        Guid? userId = null,
        bool isAuthenticated = true)
    {
        var currentUser = new Mock<ICurrentUser>();

        currentUser.SetupGet(x => x.IsAuthenticated)
            .Returns(isAuthenticated);

        currentUser.SetupGet(x => x.UserId)
            .Returns(userId ?? Guid.NewGuid());

        currentUser.Setup(x => x.IsInRole(It.IsAny<string>()))
            .Returns<string>(role => roles.Contains(role));

        return currentUser;
    }

    private static (
        UpdateCourseDetailsCommandHandler Handler,
        Mock<IUnitOfWork> UnitOfWork)
        CreateHandler(
            Mock<ICurrentUser> currentUser,
            Course? course)
    {
        var courseRepository = new Mock<ICourseRepository>();

        courseRepository
            .Setup(x => x.GetByIdAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);

        var unitOfWork = new Mock<IUnitOfWork>();

        unitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var handler = new UpdateCourseDetailsCommandHandler(
            unitOfWork.Object,
            courseRepository.Object,
            currentUser.Object,
            new FixedTimeProvider(Now));

        return (handler, unitOfWork);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now)
        : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}

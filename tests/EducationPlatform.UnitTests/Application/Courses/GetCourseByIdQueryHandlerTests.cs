
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.UseCases.Queries.GetCourseById;
using EducationPlatform.Domain.Entities;
using Moq;

namespace EducationPlatform.UnitTests.Application.Courses;

public sealed class GetCourseByIdQueryHandlerTests
{
    [Fact]
    public async Task Handle_AdminCanRetrieveAnyCourse()
    {
        // Arrange
        var teacherId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var course = CreateCourse(teacherId);
        course.Archive(DateTimeOffset.UtcNow);

        var repository = CreateRepository(course);
        var handler = CreateHandler(
            repository, adminId, true, "Admin");

        // Act
        var result = await handler.Handle(
            new GetCourseByIdQuery(course.Id),
            CancellationToken.None);

        // Assert
        Assert.Same(course, result);
    }

    [Fact]
    public async Task Handle_TeacherCanRetrieveOwnCourse()
    {
        // Arrange
        var teacherId = Guid.NewGuid();
        var course = CreateCourse(teacherId);

        var repository = CreateRepository(course);
        var handler = CreateHandler(
            repository, teacherId, true, "Teacher");

        // Act
        var result = await handler.Handle(
            new GetCourseByIdQuery(course.Id),
            CancellationToken.None);

        // Assert
        Assert.Same(course, result);
    }

    [Fact]
    public async Task Handle_TeacherCannotRetrieveAnotherTeachersCourse()
    {
        // Arrange
        var teacherId = Guid.NewGuid();
        var anotherTeacherId = Guid.NewGuid();
        var course = CreateCourse(anotherTeacherId);

        var repository = CreateRepository(course);
        var handler = CreateHandler(
            repository, teacherId, true, "Teacher");

        // Act
        var result = await handler.Handle(
            new GetCourseByIdQuery(course.Id),
            CancellationToken.None);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task Handle_StudentCanRetrievePublishedCourse()
    {
        // Arrange
        var course = CreateCourse(Guid.NewGuid());
        course.Publish(DateTimeOffset.UtcNow);

        var repository = CreateRepository(course);
        var handler = CreateHandler(
            repository, Guid.NewGuid(), true, "Student");

        // Act
        var result = await handler.Handle(
            new GetCourseByIdQuery(course.Id),
            CancellationToken.None);

        // Assert
        Assert.Same(course, result);
    }

    [Fact]
    public async Task Handle_StudentCannotRetrieveDraftCourse()
    {
        // Arrange
        var course = CreateCourse(Guid.NewGuid());

        var repository = CreateRepository(course);
        var handler = CreateHandler(
            repository, Guid.NewGuid(), true, "Student");

        // Act
        var result = await handler.Handle(
            new GetCourseByIdQuery(course.Id),
            CancellationToken.None);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task Handle_UnauthenticatedUserCannotRetrieveCourse()
    {
        // Arrange
        var repository = new Mock<ICourseRepository>();
        var handler = CreateHandler(
            repository, null, false, "Student");

        // Act
        var result = await handler.Handle(
            new GetCourseByIdQuery(Guid.NewGuid()),
            CancellationToken.None);

        // Assert
        Assert.Null(result);

        repository.Verify(
            x => x.GetByIdAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_ReturnsNullWhenCourseDoesNotExist()
    {
        // Arrange
        var courseId = Guid.NewGuid();
        var repository = new Mock<ICourseRepository>();

        repository
            .Setup(x => x.GetByIdAsync(
                courseId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Course?)null);

        var handler = CreateHandler(
            repository, Guid.NewGuid(), true, "Admin");

        // Act
        var result = await handler.Handle(
            new GetCourseByIdQuery(courseId),
            CancellationToken.None);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task Handle_UserWithoutSupportedRoleCannotRetrieveCourse()
    {
        // Arrange
        var course = CreateCourse(Guid.NewGuid());
        var repository = CreateRepository(course);

        var handler = CreateHandler(
            repository, Guid.NewGuid(), true);

        // Act
        var result = await handler.Handle(
            new GetCourseByIdQuery(course.Id),
            CancellationToken.None);

        // Assert
        Assert.Null(result);
    }

    private static Course CreateCourse(Guid teacherId)
    {
        return Course.Create(
            "Test course",
            "Test description",
            teacherId,
            DateTimeOffset.UtcNow);
    }

    private static Mock<ICourseRepository> CreateRepository(
        Course course)
    {
        var repository = new Mock<ICourseRepository>();

        repository
            .Setup(x => x.GetByIdAsync(
                course.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);

        return repository;
    }

    private static GetCourseByIdQueryHandler CreateHandler(
        Mock<ICourseRepository> repository,
        Guid? userId,
        bool isAuthenticated,
        params string[] roles)
    {
        var currentUser = new Mock<ICurrentUser>();

        currentUser.SetupGet(x => x.UserId).Returns(userId);
        currentUser.SetupGet(x => x.IsAuthenticated)
            .Returns(isAuthenticated);

        currentUser
            .Setup(x => x.IsInRole(It.IsAny<string>()))
            .Returns((string role) => roles.Contains(role));

        return new GetCourseByIdQueryHandler(
            currentUser.Object,
            repository.Object);
    }
}

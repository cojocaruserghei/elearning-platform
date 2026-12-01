
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.UseCases.Commands.PublishCourse;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.Courses;

public sealed class PublishCourseCommandHandlerTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Handle_AdminPublishingDraftCourse_ReturnsSuccess()
    {
        var teacherId = Guid.NewGuid();
        var course = CreateCourse(teacherId);

        var (handler, unitOfWork) = CreateHandler(
            course,
            Guid.NewGuid(),
            ["Admin"]);

        var result = await handler.Handle(
            new PublishCourseCommand(course.Id),
            CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Null(result.Error);
        Assert.Equal(CourseStatus.Published, course.Status);
        Assert.Equal(Now, course.UpdatedAt);

        unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_OwnerTeacherPublishingDraftCourse_ReturnsSuccess()
    {
        var teacherId = Guid.NewGuid();
        var course = CreateCourse(teacherId);

        var (handler, unitOfWork) = CreateHandler(
            course,
            teacherId,
            ["Teacher"]);

        var result = await handler.Handle(
            new PublishCourseCommand(course.Id),
            CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(CourseStatus.Published, course.Status);

        unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_TeacherPublishingAnotherTeachersCourse_ReturnsForbidden()
    {
        var course = CreateCourse(Guid.NewGuid());

        var (handler, unitOfWork) = CreateHandler(
            course,
            Guid.NewGuid(),
            ["Teacher"]);

        var result = await handler.Handle(
            new PublishCourseCommand(course.Id),
            CancellationToken.None);

        Assert.Equal(PublishCourseError.Forbidden, result.Error);
        Assert.Equal(CourseStatus.Draft, course.Status);

        VerifyNotSaved(unitOfWork);
    }

    [Fact]
    public async Task Handle_StudentPublishingCourse_ReturnsForbidden()
    {
        var course = CreateCourse(Guid.NewGuid());

        var (handler, unitOfWork) = CreateHandler(
            course,
            Guid.NewGuid(),
            ["Student"]);

        var result = await handler.Handle(
            new PublishCourseCommand(course.Id),
            CancellationToken.None);

        Assert.Equal(PublishCourseError.Forbidden, result.Error);

        VerifyNotSaved(unitOfWork);
    }

    [Fact]
    public async Task Handle_UnauthenticatedUser_ReturnsForbidden()
    {
        var course = CreateCourse(Guid.NewGuid());

        var (handler, unitOfWork) = CreateHandler(
            course,
            null,
            [],
            isAuthenticated: false);

        var result = await handler.Handle(
            new PublishCourseCommand(course.Id),
            CancellationToken.None);

        Assert.Equal(PublishCourseError.Forbidden, result.Error);

        VerifyNotSaved(unitOfWork);
    }

    [Fact]
    public async Task Handle_CourseDoesNotExist_ReturnsNotFound()
    {
        var (handler, unitOfWork) = CreateHandler(
            null,
            Guid.NewGuid(),
            ["Admin"]);

        var result = await handler.Handle(
            new PublishCourseCommand(Guid.NewGuid()),
            CancellationToken.None);

        Assert.Equal(PublishCourseError.NotFound, result.Error);

        VerifyNotSaved(unitOfWork);
    }

    [Fact]
    public async Task Handle_AlreadyPublishedCourse_ReturnsInvalidStatus()
    {
        var course = CreateCourse(Guid.NewGuid());
        course.Publish(Now);

        var (handler, unitOfWork) = CreateHandler(
            course,
            Guid.NewGuid(),
            ["Admin"]);

        var result = await handler.Handle(
            new PublishCourseCommand(course.Id),
            CancellationToken.None);

        Assert.Equal(PublishCourseError.InvalidStatus, result.Error);
        Assert.Equal(CourseStatus.Published, course.Status);

        VerifyNotSaved(unitOfWork);
    }

    [Fact]
    public async Task Handle_ArchivedCourse_ReturnsInvalidStatus()
    {
        var course = CreateCourse(Guid.NewGuid());
        course.Archive(Now);

        var (handler, unitOfWork) = CreateHandler(
            course,
            Guid.NewGuid(),
            ["Admin"]);

        var result = await handler.Handle(
            new PublishCourseCommand(course.Id),
            CancellationToken.None);

        Assert.Equal(PublishCourseError.InvalidStatus, result.Error);
        Assert.Equal(CourseStatus.Archived, course.Status);

        VerifyNotSaved(unitOfWork);
    }

    private static Course CreateCourse(Guid teacherId)
    {
        return Course.Create(
            "Test course",
            "Test description",
            teacherId,
            Now);
    }

    private static (
        PublishCourseCommandHandler Handler,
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

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var handler = new PublishCourseCommandHandler(
            unitOfWork.Object,
            courseRepository.Object,
            currentUser.Object,
            new FixedTimeProvider(Now));

        return (handler, unitOfWork);
    }

    private static void VerifyNotSaved(Mock<IUnitOfWork> unitOfWork)
    {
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

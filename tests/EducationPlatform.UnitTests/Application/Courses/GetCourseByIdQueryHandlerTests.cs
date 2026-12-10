using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Models;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.UseCases.Queries.GetCourseById;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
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
        Assert.Same(course, result?.Course);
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
        Assert.Same(course, result?.Course);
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
        Assert.Same(course, result?.Course);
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

    [Theory]
    [InlineData(CourseStatus.Draft)]
    [InlineData(CourseStatus.Archived)]
    public async Task Handle_StudentWithActiveEnrollment_CanRetrieveCourseInAnyStatus(
        CourseStatus status)
    {
        // Arrange
        var studentId = Guid.NewGuid();
        var course = CreateCourse(Guid.NewGuid(), status);

        var enrollments = CreateEnrollments(
            Enrollment.Create(course.Id, studentId, DateTimeOffset.UtcNow));

        var handler = CreateHandler(
            CreateRepository(course), studentId, true, enrollments, "Student");

        // Act
        var result = await handler.Handle(
            new GetCourseByIdQuery(course.Id),
            CancellationToken.None);

        // Assert
        Assert.Same(course, result?.Course);
    }

    [Fact]
    public async Task Handle_StudentWithWithdrawnEnrollment_CannotRetrieveDraftCourse()
    {
        // Arrange
        var studentId = Guid.NewGuid();
        var course = CreateCourse(Guid.NewGuid(), CourseStatus.Draft);

        var enrollment = Enrollment.Create(course.Id, studentId, DateTimeOffset.UtcNow);
        enrollment.Withdraw(DateTimeOffset.UtcNow);

        var handler = CreateHandler(
            CreateRepository(course), studentId, true, CreateEnrollments(enrollment), "Student");

        // Act
        var result = await handler.Handle(
            new GetCourseByIdQuery(course.Id),
            CancellationToken.None);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task Handle_StudentWithoutEnrollment_CannotRetrieveArchivedCourse()
    {
        // Arrange
        var course = CreateCourse(Guid.NewGuid(), CourseStatus.Archived);

        var handler = CreateHandler(
            CreateRepository(course), Guid.NewGuid(), true, CreateEnrollments(), "Student");

        // Act
        var result = await handler.Handle(
            new GetCourseByIdQuery(course.Id),
            CancellationToken.None);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task Handle_StudentOpeningPublishedCourse_DoesNotLookUpEnrollment()
    {
        // Arrange
        var course = CreateCourse(Guid.NewGuid(), CourseStatus.Published);
        var enrollments = CreateEnrollments();

        var handler = CreateHandler(
            CreateRepository(course), Guid.NewGuid(), true, enrollments, "Student");

        // Act
        var result = await handler.Handle(
            new GetCourseByIdQuery(course.Id),
            CancellationToken.None);

        // Assert
        Assert.Same(course, result?.Course);

        enrollments.Verify(
            x => x.GetByCourseAndStudentAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Theory]
    [InlineData("Admin", true)]
    [InlineData("Admin", false)]
    public async Task Handle_Admin_GetsTeacherNameAndStatus(string role, bool isActive)
    {
        // Arrange
        var course = CreateCourse(Guid.NewGuid());
        var handler = CreateHandlerWithTeacher(
            CreateRepository(course), Guid.NewGuid(), true, CreateEnrollments(), new UserSummary("Ana Teacher", isActive), role);

        // Act
        var result = await handler.Handle(new GetCourseByIdQuery(course.Id), CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Ana Teacher", result.TeacherDisplayName);
        Assert.Equal(isActive, result.TeacherIsActive);
    }

    [Fact]
    public async Task Handle_OwnerTeacher_GetsTeacherNameButNotStatus()
    {
        // Arrange
        var teacherId = Guid.NewGuid();
        var course = CreateCourse(teacherId);
        var handler = CreateHandlerWithTeacher(
            CreateRepository(course), teacherId, true, CreateEnrollments(), new UserSummary("Ana Teacher", true), "Teacher");

        // Act
        var result = await handler.Handle(new GetCourseByIdQuery(course.Id), CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Ana Teacher", result.TeacherDisplayName);
        Assert.Null(result.TeacherIsActive);
    }

    [Fact]
    public async Task Handle_StudentOnPublishedCourse_GetsTeacherNameButNotStatus()
    {
        // Arrange
        var course = CreateCourse(Guid.NewGuid(), CourseStatus.Published);
        var handler = CreateHandlerWithTeacher(
            CreateRepository(course), Guid.NewGuid(), true, CreateEnrollments(), new UserSummary("Ana Teacher", false), "Student");

        // Act
        var result = await handler.Handle(new GetCourseByIdQuery(course.Id), CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Ana Teacher", result.TeacherDisplayName);
        Assert.Null(result.TeacherIsActive);
    }

    [Fact]
    public async Task Handle_AdminAndMissingTeacher_GivesNoNameAndInactive()
    {
        // Arrange
        var course = CreateCourse(Guid.NewGuid());
        var handler = CreateHandlerWithTeacher(
            CreateRepository(course), Guid.NewGuid(), true, CreateEnrollments(), null, "Admin");

        // Act
        var result = await handler.Handle(new GetCourseByIdQuery(course.Id), CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Null(result.TeacherDisplayName);
        Assert.False(result.TeacherIsActive);
    }

    private static Course CreateCourse(Guid teacherId, CourseStatus status)
    {
        var course = CreateCourse(teacherId);

        if (status == CourseStatus.Published)
        {
            course.Publish(DateTimeOffset.UtcNow);
        }
        else if (status == CourseStatus.Archived)
        {
            course.Archive(DateTimeOffset.UtcNow);
        }

        return course;
    }

    private static Mock<IEnrollmentRepository> CreateEnrollments(
        params Enrollment[] enrollments)
    {
        var repository = new Mock<IEnrollmentRepository>();

        repository
            .Setup(x => x.GetByCourseAndStudentAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid courseId, Guid studentId, CancellationToken _) =>
                enrollments.SingleOrDefault(enrollment =>
                    enrollment.CourseId == courseId &&
                    enrollment.StudentId == studentId));

        return repository;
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
        return CreateHandler(repository, userId, isAuthenticated, CreateEnrollments(), roles);
    }

    private static GetCourseByIdQueryHandler CreateHandler(
        Mock<ICourseRepository> repository,
        Guid? userId,
        bool isAuthenticated,
        Mock<IEnrollmentRepository> enrollments,
        params string[] roles)
    {
        return CreateHandlerWithTeacher(repository, userId, isAuthenticated, enrollments, new UserSummary("Ana Teacher", true), roles);
    }

    private static GetCourseByIdQueryHandler CreateHandlerWithTeacher(
        Mock<ICourseRepository> repository,
        Guid? userId,
        bool isAuthenticated,
        Mock<IEnrollmentRepository> enrollments,
        UserSummary? teacher,
        params string[] roles)
    {
        var profiles = new Mock<IUserProfileRepository>();
        profiles
            .Setup(x => x.GetSummaryAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(teacher);

        var currentUser = new Mock<ICurrentUser>();

        currentUser.SetupGet(x => x.UserId).Returns(userId);
        currentUser.SetupGet(x => x.IsAuthenticated)
            .Returns(isAuthenticated);

        currentUser
            .Setup(x => x.IsInRole(It.IsAny<string>()))
            .Returns((string role) => roles.Contains(role));

        return new GetCourseByIdQueryHandler(
            currentUser.Object,
            repository.Object,
            enrollments.Object,
            profiles.Object);
    }
}

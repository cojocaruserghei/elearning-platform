using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Enrollments.DTO;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.Enrollments.UseCases.Queries.GetCourseRoster;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.Enrollments;

/// <summary>FR-009c: the owning teacher and admins read a course's roster; only admins see emails.</summary>
public sealed class GetCourseRosterQueryHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    private readonly Guid teacherId = Guid.NewGuid();
    private readonly Mock<ICurrentUser> currentUser = new();
    private readonly Mock<ICourseRepository> courseRepository = new();
    private readonly Mock<IEnrollmentRepository> enrollmentRepository = new();

    [Fact]
    public async Task Handle_Admin_ReturnsRosterWithEmails()
    {
        // Arrange
        var course = ArrangeCourse(CourseStatus.Archived);
        ArrangeRoster(course.Id, 2, 3, 23);
        AuthenticateAs(Guid.NewGuid(), "Admin");

        // Act
        var result = await Handle(course.Id, 2, 3);

        // Assert
        Assert.True(result.Succeeded);
        Assert.Equal(23, result.TotalCount);
        Assert.Equal(8, result.TotalPages);
        Assert.All(result.Items!, entry => Assert.NotNull(entry.Email));
    }

    [Fact]
    public async Task Handle_OwningTeacher_ReturnsRosterWithoutEmails()
    {
        // Arrange
        var course = ArrangeCourse(CourseStatus.Published);
        ArrangeRoster(course.Id, 1, 20, 2);
        AuthenticateAs(teacherId, "Teacher");

        // Act
        var result = await Handle(course.Id, 1, 20);

        // Assert
        Assert.True(result.Succeeded);
        Assert.Equal(2, result.Items!.Count);
        Assert.All(result.Items, entry => Assert.Null(entry.Email));
        Assert.Contains(result.Items, entry => entry.IsBlocked);
    }

    [Fact]
    public async Task Handle_TeacherOfAnotherCourse_ReturnsForbidden()
    {
        // Arrange
        var course = ArrangeCourse(CourseStatus.Published);
        AuthenticateAs(Guid.NewGuid(), "Teacher");

        // Act
        var result = await Handle(course.Id, 1, 20);

        // Assert
        Assert.Equal(GetCourseRosterError.Forbidden, result.Error);
        VerifyRosterNotRead();
    }

    [Fact]
    public async Task Handle_Student_ReturnsForbidden()
    {
        // Arrange
        AuthenticateAs(Guid.NewGuid(), "Student");

        // Act
        var result = await Handle(Guid.NewGuid(), 1, 20);

        // Assert
        Assert.Equal(GetCourseRosterError.Forbidden, result.Error);
        courseRepository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_CourseMissing_ReturnsCourseNotFound()
    {
        // Arrange
        AuthenticateAs(Guid.NewGuid(), "Admin");

        // Act
        var result = await Handle(Guid.NewGuid(), 1, 20);

        // Assert
        Assert.Equal(GetCourseRosterError.CourseNotFound, result.Error);
        VerifyRosterNotRead();
    }

    private Task<GetCourseRosterResult> Handle(Guid courseId, int pageNumber, int pageSize) =>
        new GetCourseRosterQueryHandler(currentUser.Object, courseRepository.Object, enrollmentRepository.Object)
            .Handle(new GetCourseRosterQuery(courseId, pageNumber, pageSize), CancellationToken.None);

    private void AuthenticateAs(Guid userId, string role)
    {
        currentUser.SetupGet(x => x.IsAuthenticated).Returns(true);
        currentUser.SetupGet(x => x.UserId).Returns(userId);
        currentUser.Setup(x => x.IsInRole(It.IsAny<string>())).Returns<string>(r => r == role);
    }

    private Course ArrangeCourse(CourseStatus status)
    {
        var course = Course.Create("Course", null, teacherId, Now.AddDays(-30));

        if (status == CourseStatus.Published)
        {
            course.Publish(Now.AddDays(-20));
        }
        else if (status == CourseStatus.Archived)
        {
            course.Archive(Now.AddDays(-1));
        }

        courseRepository
            .Setup(x => x.GetByIdAsync(course.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);
        return course;
    }

    private void ArrangeRoster(Guid courseId, int pageNumber, int pageSize, int totalCount)
    {
        IReadOnlyList<CourseRosterEntry> entries =
        [
            new(Guid.NewGuid(), "Ana", "ana@example.test", EnrollmentStatus.Active, Now.AddDays(-5), null, false),
            new(Guid.NewGuid(), "Ion", "ion@example.test", EnrollmentStatus.Withdrawn, Now.AddDays(-9), Now.AddDays(-2), true)
        ];

        enrollmentRepository
            .Setup(x => x.GetRosterAsync(courseId, pageNumber, pageSize, It.IsAny<CancellationToken>()))
            .ReturnsAsync((entries, totalCount));
    }

    private void VerifyRosterNotRead() =>
        enrollmentRepository.Verify(
            x => x.GetRosterAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
}

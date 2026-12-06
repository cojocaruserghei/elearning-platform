using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.Enrollments.UseCases.Commands.RemoveStudentFromCourse;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.Enrollments;

/// <summary>FR-006b and FR-006c: the owning teacher or an admin removes a student.</summary>
public sealed class RemoveStudentFromCourseCommandHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    private readonly Guid teacherId = Guid.NewGuid();
    private readonly Guid studentId = Guid.NewGuid();
    private readonly Mock<ICurrentUser> currentUser = new();
    private readonly Mock<ICourseRepository> courseRepository = new();
    private readonly Mock<IEnrollmentRepository> enrollmentRepository = new();
    private readonly Mock<IUnitOfWork> unitOfWork = new();
    private readonly Mock<ICourseClassroomEvictor> classroomEvictor = new();

    [Fact]
    public async Task Handle_OwningTeacher_WithdrawsAndBlocks()
    {
        // Arrange
        var course = ArrangeCourse(CourseStatus.Published);
        var enrollment = ArrangeEnrollment(course.Id);
        AuthenticateAs(teacherId, "Teacher");

        // Act
        var result = await Handle(course.Id);

        // Assert
        Assert.True(result.Succeeded);
        Assert.Equal(EnrollmentStatus.Withdrawn, enrollment.Status);
        Assert.Equal(Now, enrollment.WithdrawnAt);
        Assert.Equal(teacherId, enrollment.RemovedBy);
        VerifySaved(Times.Once());
        // 017 research R6.
        classroomEvictor.Verify(
            x => x.EvictStudentAsync(course.Id, studentId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_AdminOfAnyCourse_WithdrawsAndBlocks()
    {
        // Arrange
        var adminId = Guid.NewGuid();
        var course = ArrangeCourse(CourseStatus.Draft);
        var enrollment = ArrangeEnrollment(course.Id);
        AuthenticateAs(adminId, "Admin");

        // Act
        var result = await Handle(course.Id);

        // Assert
        Assert.True(result.Succeeded);
        Assert.Equal(adminId, enrollment.RemovedBy);
    }

    [Fact]
    public async Task Handle_TeacherOfAnotherCourse_ReturnsForbidden()
    {
        // Arrange
        var course = ArrangeCourse(CourseStatus.Published);
        var enrollment = ArrangeEnrollment(course.Id);
        AuthenticateAs(Guid.NewGuid(), "Teacher");

        // Act
        var result = await Handle(course.Id);

        // Assert
        Assert.Equal(RemoveStudentFromCourseError.Forbidden, result.Error);
        Assert.Equal(EnrollmentStatus.Active, enrollment.Status);
        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task Handle_Student_ReturnsForbiddenWithoutLoadingTheCourse()
    {
        // Arrange
        AuthenticateAs(studentId, "Student");

        // Act
        var result = await Handle(Guid.NewGuid());

        // Assert
        Assert.Equal(RemoveStudentFromCourseError.Forbidden, result.Error);
        courseRepository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_Unauthenticated_ReturnsForbidden()
    {
        // Arrange
        currentUser.SetupGet(x => x.IsAuthenticated).Returns(false);

        // Act
        var result = await Handle(Guid.NewGuid());

        // Assert
        Assert.Equal(RemoveStudentFromCourseError.Forbidden, result.Error);
    }

    [Fact]
    public async Task Handle_CourseMissing_ReturnsCourseNotFound()
    {
        // Arrange
        AuthenticateAs(Guid.NewGuid(), "Admin");

        // Act
        var result = await Handle(Guid.NewGuid());

        // Assert
        Assert.Equal(RemoveStudentFromCourseError.CourseNotFound, result.Error);
    }

    [Fact]
    public async Task Handle_StudentNotEnrolled_ReturnsEnrollmentNotFound()
    {
        // Arrange
        var course = ArrangeCourse(CourseStatus.Published);
        AuthenticateAs(teacherId, "Teacher");

        // Act
        var result = await Handle(course.Id);

        // Assert
        Assert.Equal(RemoveStudentFromCourseError.EnrollmentNotFound, result.Error);
        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task Handle_ArchivedCourse_ReturnsCourseArchived()
    {
        // Arrange
        var course = ArrangeCourse(CourseStatus.Archived);
        var enrollment = ArrangeEnrollment(course.Id);
        AuthenticateAs(teacherId, "Teacher");

        // Act
        var result = await Handle(course.Id);

        // Assert
        Assert.Equal(RemoveStudentFromCourseError.CourseArchived, result.Error);
        Assert.Equal(EnrollmentStatus.Active, enrollment.Status);
        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task Handle_AlreadyWithdrawn_ReturnsAlreadyWithdrawnAndDoesNotBlock()
    {
        // Arrange
        var course = ArrangeCourse(CourseStatus.Published);
        var enrollment = ArrangeEnrollment(course.Id);
        enrollment.Withdraw(Now.AddDays(-1));
        AuthenticateAs(teacherId, "Teacher");

        // Act
        var result = await Handle(course.Id);

        // Assert
        Assert.Equal(RemoveStudentFromCourseError.AlreadyWithdrawn, result.Error);
        Assert.False(enrollment.IsBlocked);
        VerifySaved(Times.Never());
        classroomEvictor.VerifyNoOtherCalls();
    }

    private Task<RemoveStudentFromCourseResult> Handle(Guid courseId) =>
        new RemoveStudentFromCourseCommandHandler(
                currentUser.Object,
                courseRepository.Object,
                enrollmentRepository.Object,
                unitOfWork.Object,
                new FixedTimeProvider(Now),
                classroomEvictor.Object)
            .Handle(new RemoveStudentFromCourseCommand(courseId, studentId), CancellationToken.None);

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

    private Enrollment ArrangeEnrollment(Guid courseId)
    {
        var enrollment = Enrollment.Create(courseId, studentId, Now.AddDays(-10));
        enrollmentRepository
            .Setup(x => x.GetByCourseAndStudentAsync(courseId, studentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(enrollment);
        return enrollment;
    }

    private void VerifySaved(Times times) =>
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), times);

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}

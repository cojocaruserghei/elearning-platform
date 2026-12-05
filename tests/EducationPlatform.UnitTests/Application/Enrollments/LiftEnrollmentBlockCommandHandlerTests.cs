using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.Enrollments.UseCases.Commands.LiftEnrollmentBlock;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.Enrollments;

/// <summary>FR-006c: the owning teacher or an admin lets a removed student enroll again.</summary>
public sealed class LiftEnrollmentBlockCommandHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    private readonly Guid teacherId = Guid.NewGuid();
    private readonly Guid studentId = Guid.NewGuid();
    private readonly Mock<ICurrentUser> currentUser = new();
    private readonly Mock<ICourseRepository> courseRepository = new();
    private readonly Mock<IEnrollmentRepository> enrollmentRepository = new();
    private readonly Mock<IUnitOfWork> unitOfWork = new();

    [Theory]
    [InlineData("Teacher")]
    [InlineData("Admin")]
    public async Task Handle_BlockedEnrollment_LiftsBlockAndStaysWithdrawn(string role)
    {
        // Arrange
        var course = ArrangeCourse();
        var enrollment = ArrangeEnrollment(course.Id, blocked: true);
        AuthenticateAs(role == "Teacher" ? teacherId : Guid.NewGuid(), role);

        // Act
        var result = await Handle(course.Id);

        // Assert
        Assert.True(result.Succeeded);
        Assert.False(enrollment.IsBlocked);
        Assert.Equal(EnrollmentStatus.Withdrawn, enrollment.Status);
        VerifySaved(Times.Once());
    }

    [Fact]
    public async Task Handle_NotBlocked_ReturnsNotBlocked()
    {
        // Arrange
        var course = ArrangeCourse();
        ArrangeEnrollment(course.Id, blocked: false);
        AuthenticateAs(teacherId, "Teacher");

        // Act
        var result = await Handle(course.Id);

        // Assert
        Assert.Equal(LiftEnrollmentBlockError.NotBlocked, result.Error);
        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task Handle_TeacherOfAnotherCourse_ReturnsForbidden()
    {
        // Arrange
        var course = ArrangeCourse();
        var enrollment = ArrangeEnrollment(course.Id, blocked: true);
        AuthenticateAs(Guid.NewGuid(), "Teacher");

        // Act
        var result = await Handle(course.Id);

        // Assert
        Assert.Equal(LiftEnrollmentBlockError.Forbidden, result.Error);
        Assert.True(enrollment.IsBlocked);
        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task Handle_Student_ReturnsForbidden()
    {
        // Arrange
        AuthenticateAs(studentId, "Student");

        // Act
        var result = await Handle(Guid.NewGuid());

        // Assert
        Assert.Equal(LiftEnrollmentBlockError.Forbidden, result.Error);
        courseRepository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_CourseMissing_ReturnsCourseNotFound()
    {
        // Arrange
        AuthenticateAs(Guid.NewGuid(), "Admin");

        // Act
        var result = await Handle(Guid.NewGuid());

        // Assert
        Assert.Equal(LiftEnrollmentBlockError.CourseNotFound, result.Error);
    }

    [Fact]
    public async Task Handle_StudentNotEnrolled_ReturnsEnrollmentNotFound()
    {
        // Arrange
        var course = ArrangeCourse();
        AuthenticateAs(teacherId, "Teacher");

        // Act
        var result = await Handle(course.Id);

        // Assert
        Assert.Equal(LiftEnrollmentBlockError.EnrollmentNotFound, result.Error);
    }

    private Task<LiftEnrollmentBlockResult> Handle(Guid courseId) =>
        new LiftEnrollmentBlockCommandHandler(
                currentUser.Object,
                courseRepository.Object,
                enrollmentRepository.Object,
                unitOfWork.Object)
            .Handle(new LiftEnrollmentBlockCommand(courseId, studentId), CancellationToken.None);

    private void AuthenticateAs(Guid userId, string role)
    {
        currentUser.SetupGet(x => x.IsAuthenticated).Returns(true);
        currentUser.SetupGet(x => x.UserId).Returns(userId);
        currentUser.Setup(x => x.IsInRole(It.IsAny<string>())).Returns<string>(r => r == role);
    }

    private Course ArrangeCourse()
    {
        var course = Course.Create("Course", null, teacherId, Now.AddDays(-30));
        course.Publish(Now.AddDays(-20));
        courseRepository
            .Setup(x => x.GetByIdAsync(course.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);
        return course;
    }

    private Enrollment ArrangeEnrollment(Guid courseId, bool blocked)
    {
        var enrollment = Enrollment.Create(courseId, studentId, Now.AddDays(-10));

        if (blocked)
        {
            enrollment.RemoveByStaff(teacherId, Now.AddDays(-1));
        }
        else
        {
            enrollment.Withdraw(Now.AddDays(-1));
        }

        enrollmentRepository
            .Setup(x => x.GetByCourseAndStudentAsync(courseId, studentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(enrollment);
        return enrollment;
    }

    private void VerifySaved(Times times) =>
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), times);
}


using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.UnitTests.Domain.Entities;

public class EnrollmentTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private static Enrollment CreateEnrollment()
    {
        return Enrollment.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Now);
    }

    [Fact]
    public void Create_ShouldInitializeActiveEnrollment()
    {
        var courseId = Guid.NewGuid();
        var studentId = Guid.NewGuid();

        var enrollment = Enrollment.Create(
            courseId,
            studentId,
            Now);

        Assert.NotEqual(Guid.Empty, enrollment.Id);
        Assert.Equal(courseId, enrollment.CourseId);
        Assert.Equal(studentId, enrollment.StudentId);
        Assert.Equal(EnrollmentStatus.Active, enrollment.Status);
        Assert.Equal(Now, enrollment.EnrolledAt);
        Assert.Null(enrollment.WithdrawnAt);
    }

    [Fact]
    public void Create_ShouldRejectEmptyCourseId()
    {
        Assert.Throws<ArgumentException>(() =>
            Enrollment.Create(
                Guid.Empty,
                Guid.NewGuid(),
                Now));
    }

    [Fact]
    public void Create_ShouldRejectEmptyStudentId()
    {
        Assert.Throws<ArgumentException>(() =>
            Enrollment.Create(
                Guid.NewGuid(),
                Guid.Empty,
                Now));
    }

    [Fact]
    public void Withdraw_ShouldChangeStatusAndSetWithdrawalDate()
    {
        var enrollment = CreateEnrollment();
        var withdrawnAt = Now.AddDays(5);

        enrollment.Withdraw(withdrawnAt);

        Assert.Equal(EnrollmentStatus.Withdrawn, enrollment.Status);
        Assert.Equal(withdrawnAt, enrollment.WithdrawnAt);
        Assert.Equal(Now, enrollment.EnrolledAt);
    }

    [Fact]
    public void Withdraw_ShouldRejectAlreadyWithdrawnEnrollment()
    {
        var enrollment = CreateEnrollment();
        enrollment.Withdraw(Now.AddDays(1));

        Assert.Throws<InvalidOperationException>(() =>
            enrollment.Withdraw(Now.AddDays(2)));
    }

    [Fact]
    public void Reactivate_ShouldRestoreActiveStatus()
    {
        var enrollment = CreateEnrollment();
        enrollment.Withdraw(Now.AddDays(5));

        var reactivatedAt = Now.AddDays(10);

        enrollment.Reactivate(reactivatedAt);

        Assert.Equal(EnrollmentStatus.Active, enrollment.Status);
        Assert.Equal(reactivatedAt, enrollment.EnrolledAt);
        Assert.Null(enrollment.WithdrawnAt);
    }

    [Fact]
    public void Reactivate_ShouldPreserveEnrollmentIdentity()
    {
        var enrollment = CreateEnrollment();

        var enrollmentId = enrollment.Id;
        var courseId = enrollment.CourseId;
        var studentId = enrollment.StudentId;

        enrollment.Withdraw(Now.AddDays(5));
        enrollment.Reactivate(Now.AddDays(10));

        Assert.Equal(enrollmentId, enrollment.Id);
        Assert.Equal(courseId, enrollment.CourseId);
        Assert.Equal(studentId, enrollment.StudentId);
    }

    [Fact]
    public void Reactivate_ShouldRejectActiveEnrollment()
    {
        var enrollment = CreateEnrollment();

        Assert.Throws<InvalidOperationException>(() =>
            enrollment.Reactivate(Now.AddDays(1)));
    }
}

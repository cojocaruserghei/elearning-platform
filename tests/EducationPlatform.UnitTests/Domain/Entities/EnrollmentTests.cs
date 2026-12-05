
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

    // FR-006b, FR-006c: removal by staff.

    [Fact]
    public void RemoveByStaff_WithdrawsAndBlocks()
    {
        var enrollment = CreateEnrollment();
        var staffId = Guid.NewGuid();

        enrollment.RemoveByStaff(staffId, Now.AddDays(1));

        Assert.Equal(EnrollmentStatus.Withdrawn, enrollment.Status);
        Assert.Equal(Now.AddDays(1), enrollment.WithdrawnAt);
        Assert.Equal(staffId, enrollment.RemovedBy);
        Assert.True(enrollment.IsBlocked);
    }

    [Fact]
    public void RemoveByStaff_WhenWithdrawn_Throws()
    {
        var enrollment = CreateEnrollment();
        enrollment.Withdraw(Now.AddDays(1));

        Assert.Throws<InvalidOperationException>(
            () => enrollment.RemoveByStaff(Guid.NewGuid(), Now.AddDays(2)));
        Assert.False(enrollment.IsBlocked);
    }

    [Fact]
    public void RemoveByStaff_WithEmptyStaffId_Throws()
    {
        var enrollment = CreateEnrollment();

        Assert.Throws<ArgumentException>(
            () => enrollment.RemoveByStaff(Guid.Empty, Now.AddDays(1)));
        Assert.Equal(EnrollmentStatus.Active, enrollment.Status);
    }

    [Fact]
    public void Withdraw_BySelf_NeverBlocks()
    {
        var enrollment = CreateEnrollment();

        enrollment.Withdraw(Now.AddDays(1));

        Assert.False(enrollment.IsBlocked);
        Assert.Null(enrollment.RemovedBy);
    }

    [Fact]
    public void Reactivate_WhenBlocked_Throws()
    {
        var enrollment = CreateEnrollment();
        enrollment.RemoveByStaff(Guid.NewGuid(), Now.AddDays(1));

        Assert.Throws<InvalidOperationException>(
            () => enrollment.Reactivate(Now.AddDays(2)));
        Assert.Equal(EnrollmentStatus.Withdrawn, enrollment.Status);
    }

    [Fact]
    public void LiftRemovalBlock_ClearsBlockAndKeepsWithdrawn()
    {
        var enrollment = CreateEnrollment();
        enrollment.RemoveByStaff(Guid.NewGuid(), Now.AddDays(1));

        enrollment.LiftRemovalBlock();

        Assert.False(enrollment.IsBlocked);
        Assert.Null(enrollment.RemovedBy);
        Assert.Equal(EnrollmentStatus.Withdrawn, enrollment.Status);

        enrollment.Reactivate(Now.AddDays(2));
        Assert.Equal(EnrollmentStatus.Active, enrollment.Status);
    }

    [Fact]
    public void LiftRemovalBlock_WhenNotBlocked_Throws()
    {
        var enrollment = CreateEnrollment();
        enrollment.Withdraw(Now.AddDays(1));

        Assert.Throws<InvalidOperationException>(() => enrollment.LiftRemovalBlock());
    }
}

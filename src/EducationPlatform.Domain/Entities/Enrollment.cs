using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Domain.Entities;

public sealed class Enrollment
{
    private Enrollment()
    {
    }

    public Guid Id { get; private set; }

    public Guid CourseId { get; private set; }

    public Guid StudentId { get; private set; }

    public EnrollmentStatus Status { get; private set; }

    public DateTimeOffset EnrolledAt { get; private set; }

    public DateTimeOffset? WithdrawnAt { get; private set; }

    /// <summary>
    /// The teacher or admin who removed the student (FR-006b). While set, the student can't enroll again
    /// by themselves (FR-006c).
    /// </summary>
    public Guid? RemovedBy { get; private set; }

    public bool IsBlocked => RemovedBy is not null;

    public Course Course { get; private set; } = null!;

    public static Enrollment Create(
        Guid courseId,
        Guid studentId,
        DateTimeOffset enrolledAt)
    {
        if (courseId == Guid.Empty)
        {
            throw new ArgumentException("An enrollment must reference a course.", nameof(courseId));
        }

        if (studentId == Guid.Empty)
        {
            throw new ArgumentException("An enrollment must reference a student.", nameof(studentId));
        }

        return new Enrollment
        {
            Id = Guid.NewGuid(),
            CourseId = courseId,
            StudentId = studentId,
            Status = EnrollmentStatus.Active,
            EnrolledAt = enrolledAt
        };
    }

    public void Withdraw(DateTimeOffset withdrawnAt)
    {
        if (Status != EnrollmentStatus.Active)
        {
            throw new InvalidOperationException("Only active enrollments can be withdrawn.");
        }

        Status = EnrollmentStatus.Withdrawn;
        WithdrawnAt = withdrawnAt;
    }

    public void RemoveByStaff(Guid removedBy, DateTimeOffset withdrawnAt)
    {
        if (removedBy == Guid.Empty)
        {
            throw new ArgumentException("A removal must record who removed the student.", nameof(removedBy));
        }

        Withdraw(withdrawnAt);
        RemovedBy = removedBy;
    }

    public void LiftRemovalBlock()
    {
        if (!IsBlocked)
        {
            throw new InvalidOperationException("Only enrollments removed by staff can be unblocked.");
        }

        RemovedBy = null;
    }

    public void Reactivate(DateTimeOffset enrolledAt)
    {
        if (Status != EnrollmentStatus.Withdrawn)
        {
            throw new InvalidOperationException("Only withdrawn enrollments can be reactivated.");
        }

        if (IsBlocked)
        {
            throw new InvalidOperationException(
                "A student removed by staff can't enroll again until the block is lifted.");
        }

        Status = EnrollmentStatus.Active;
        EnrolledAt = enrolledAt;
        WithdrawnAt = null;
    }
}

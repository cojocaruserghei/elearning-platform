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

    public void Reactivate(DateTimeOffset enrolledAt)
    {
        if (Status != EnrollmentStatus.Withdrawn)
        {
            throw new InvalidOperationException("Only withdrawn enrollments can be reactivated.");
        }

        Status = EnrollmentStatus.Active;
        EnrolledAt = enrolledAt;
        WithdrawnAt = null;
    }
}

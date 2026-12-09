using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Notifications.Interfaces;

/// <summary>Tells a course's teacher that a student enrolled (025 research R2).</summary>
public interface IEnrollmentNotifier
{
    /// <summary>
    /// Adds the teacher's notification to the current unit of work; the caller saves it with the enrollment.
    /// <paramref name="studentName"/> is the student's display name, or empty: never an email address or
    /// user name (FR-002).
    /// </summary>
    Task StudentEnrolledAsync(
        Course course,
        string? studentName,
        bool viaInvitation,
        CancellationToken cancellationToken);
}

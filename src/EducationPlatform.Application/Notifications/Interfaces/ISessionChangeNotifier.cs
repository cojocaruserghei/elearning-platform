using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Notifications.Interfaces;

/// <summary>
/// Tells a course's Active students about session changes (US3, 003 FR-015). The Create, Reschedule and
/// Cancel handlers call it right before <c>SaveChangesAsync</c>, so the notifications are saved with the
/// change or not at all. Archiving a course doesn't call it (research R2).
/// </summary>
public interface ISessionChangeNotifier
{
    Task SessionScheduledAsync(Course course, CourseSession session, CancellationToken cancellationToken);

    /// <summary><paramref name="session"/> already has its new times.</summary>
    Task SessionRescheduledAsync(
        Course course,
        CourseSession session,
        DateTimeOffset previousStartsAt,
        DateTimeOffset previousEndsAt,
        string? reason,
        CancellationToken cancellationToken);

    Task SessionCancelledAsync(Course course, CourseSession session, string? reason, CancellationToken cancellationToken);
}

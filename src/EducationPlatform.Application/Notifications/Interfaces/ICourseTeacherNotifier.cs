using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Notifications.Interfaces;

/// <summary>
/// Tells the new and the former teacher that a course changed teacher (027 FR-007). The reassign handler calls it
/// right before <c>SaveChangesAsync</c>, so the notifications are saved with the change or not at all.
/// </summary>
public interface ICourseTeacherNotifier
{
    /// <summary><paramref name="course"/> already has its new teacher.</summary>
    Task TeacherChangedAsync(Course course, Guid previousTeacherId, CancellationToken cancellationToken);
}

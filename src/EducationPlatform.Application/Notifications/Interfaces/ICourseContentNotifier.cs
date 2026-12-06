using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Notifications.Interfaces;

/// <summary>
/// Notifications for course materials and FAQ entries (spec 012 FR-008, research R7). Callers call it
/// right before <c>SaveChangesAsync</c>, so the notifications are saved with the change or not at all.
/// Deleting materials and deleting or reordering FAQ entries notify no one (US4 AC2).
/// </summary>
public interface ICourseContentNotifier
{
    /// <summary><c>MaterialAdded</c> to the Active students, combined per course for 5 minutes.</summary>
    Task MaterialAddedAsync(Course course, CourseMaterial material, CancellationToken cancellationToken);

    /// <summary><c>MaterialRejected</c> to the uploader of an infected file.</summary>
    Task MaterialRejectedAsync(Course course, CourseMaterial material, CancellationToken cancellationToken);

    /// <summary><c>FaqUpdated</c> to the Active students when an entry is added or edited.</summary>
    Task FaqUpdatedAsync(Course course, CourseFaqItem item, CancellationToken cancellationToken);
}

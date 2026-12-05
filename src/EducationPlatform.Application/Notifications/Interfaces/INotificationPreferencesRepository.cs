using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Notifications.Interfaces;

public interface INotificationPreferencesRepository
{
    /// <summary>The user's preferences, tracked, or null when they never chose.</summary>
    Task<NotificationPreferences?> GetAsync(Guid userId, CancellationToken cancellationToken = default);

    Task AddAsync(NotificationPreferences preferences, CancellationToken cancellationToken = default);
}

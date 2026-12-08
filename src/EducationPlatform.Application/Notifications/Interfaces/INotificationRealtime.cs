using EducationPlatform.Application.Notifications.DTO;

namespace EducationPlatform.Application.Notifications.Interfaces;

/// <summary>
/// Pushes notification changes to the recipient's open pages (022 contracts/notifications-hub.md). Best
/// effort: callers send only after the change committed, and a lost message is caught up on reconnect.
/// </summary>
public interface INotificationRealtime
{
    /// <summary>Each notification goes to its own recipient as <c>NotificationReceived</c>.</summary>
    Task NotificationsCreatedAsync(
        IReadOnlyCollection<RealtimeNotification> notifications,
        CancellationToken cancellationToken = default);

    /// <summary>Combined notifications (payload replaced while unread), as <c>NotificationUpdated</c>.</summary>
    Task NotificationsUpdatedAsync(
        IReadOnlyCollection<RealtimeNotification> notifications,
        CancellationToken cancellationToken = default);

    /// <summary>Tells the user's pages that one or all of their notifications were marked read.</summary>
    Task ReadStateChangedAsync(Guid userId, CancellationToken cancellationToken = default);
}

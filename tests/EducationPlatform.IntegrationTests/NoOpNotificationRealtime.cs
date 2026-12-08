using EducationPlatform.Application.Notifications.DTO;
using EducationPlatform.Application.Notifications.Interfaces;

namespace EducationPlatform.IntegrationTests;

/// <summary>For handlers built by hand in tests that have no hub to tell.</summary>
internal sealed class NoOpNotificationRealtime : INotificationRealtime
{
    public Task NotificationsCreatedAsync(
        IReadOnlyCollection<RealtimeNotification> notifications,
        CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task NotificationsUpdatedAsync(
        IReadOnlyCollection<RealtimeNotification> notifications,
        CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task ReadStateChangedAsync(Guid userId, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;
}

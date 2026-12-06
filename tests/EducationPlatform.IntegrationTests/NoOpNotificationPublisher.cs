using EducationPlatform.Application.Notifications;
using EducationPlatform.Application.Notifications.Interfaces;

namespace EducationPlatform.IntegrationTests;

/// <summary>Ignores notifications, for tests of handlers that publish them as a side effect.</summary>
internal sealed class NoOpNotificationPublisher : INotificationPublisher
{
    public Task PublishAsync(NotificationRequest request, CancellationToken cancellationToken) => Task.CompletedTask;

    public void QueueEmail(NotificationEmail email, Recipient recipient)
    {
    }
}

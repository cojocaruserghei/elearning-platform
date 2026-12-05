namespace EducationPlatform.Application.Notifications.Interfaces;

public interface INotificationPublisher
{
    /// <summary>
    /// Adds one notification per active recipient to the current unit of work, and queues the optional
    /// email for those who want it. Nothing is stored or sent unless the caller's
    /// <c>IUnitOfWork.SaveChangesAsync</c> succeeds (FR-004).
    /// </summary>
    Task PublishAsync(NotificationRequest request, CancellationToken cancellationToken);
}

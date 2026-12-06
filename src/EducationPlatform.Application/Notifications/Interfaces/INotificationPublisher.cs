namespace EducationPlatform.Application.Notifications.Interfaces;

public interface INotificationPublisher
{
    /// <summary>
    /// Adds one notification per active recipient to the current unit of work, and queues the optional
    /// email for those who want it. Nothing is stored or sent unless the caller's
    /// <c>IUnitOfWork.SaveChangesAsync</c> succeeds (FR-004).
    /// </summary>
    Task PublishAsync(NotificationRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Queues one email for <paramref name="recipient"/> with the unsubscribe links, as
    /// <see cref="PublishAsync"/> does, without adding a notification. For emails sent later than their
    /// notification (012's combined <c>MaterialAdded</c> email). The caller checks the preference and saves.
    /// </summary>
    void QueueEmail(NotificationEmail email, Recipient recipient);
}

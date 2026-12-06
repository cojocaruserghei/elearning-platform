using System.Text.Json;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.Notifications.Emails;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Application.Notifications.Payloads;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Notifications.Jobs.SendMaterialAddedEmail;

/// <summary>
/// Reads the combined notification's final count and queues one email, if the recipient still wants
/// email. A notification that was cleaned up, or a recipient who left, sends nothing.
/// </summary>
public sealed class SendMaterialAddedEmailJobHandler(
    INotificationRepository notifications,
    IRecipientDirectory recipientDirectory,
    INotificationPublisher publisher,
    IUnitOfWork unitOfWork) : IJobHandler<SendMaterialAddedEmailJob>
{
    public async Task HandleAsync(SendMaterialAddedEmailJob job, CancellationToken cancellationToken)
    {
        var notification = await notifications.GetForUserAsync(job.NotificationId, job.UserId, cancellationToken);
        if (notification is null || notification.Type != NotificationType.MaterialAdded)
        {
            return;
        }

        var recipients = await recipientDirectory.GetActiveRecipientsAsync([job.UserId], cancellationToken);
        var recipient = recipients.FirstOrDefault();
        if (recipient is null || !recipient.EmailNotificationsEnabled)
        {
            return;
        }

        var payload = JsonSerializer.Deserialize<MaterialAddedPayload>(
            notification.PayloadJson,
            NotificationPayloads.JsonOptions);
        if (payload is null)
        {
            return;
        }

        publisher.QueueEmail(
            NotificationEmail.Of(new MaterialAddedEmail(
                recipient.DisplayName,
                payload.CourseId,
                payload.CourseTitle,
                payload.Count,
                payload.LatestTitle)),
            recipient);

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

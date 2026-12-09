using System.Text.Json;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.Notifications.Emails;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Application.Notifications.Payloads;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Notifications.Jobs.SendStudentEnrolledEmail;

/// <summary>
/// Reads the combined notification's final payload and queues one email, if the teacher still wants email.
/// A notification that was cleaned up, or a teacher who left, sends nothing (025 research R5).
/// </summary>
public sealed class SendStudentEnrolledEmailJobHandler(
    INotificationRepository notifications,
    IRecipientDirectory recipientDirectory,
    INotificationPublisher publisher,
    IUnitOfWork unitOfWork) : IJobHandler<SendStudentEnrolledEmailJob>
{
    public async Task HandleAsync(SendStudentEnrolledEmailJob job, CancellationToken cancellationToken)
    {
        var notification = await notifications.GetForUserAsync(job.NotificationId, job.UserId, cancellationToken);
        if (notification is null || notification.Type != NotificationType.StudentEnrolled)
        {
            return;
        }

        var recipients = await recipientDirectory.GetActiveRecipientsAsync([job.UserId], cancellationToken);
        var recipient = recipients.FirstOrDefault();
        if (recipient is null || !recipient.EmailNotificationsEnabled)
        {
            return;
        }

        var payload = JsonSerializer.Deserialize<StudentEnrolledPayload>(
            notification.PayloadJson,
            NotificationPayloads.JsonOptions);
        if (payload is null)
        {
            return;
        }

        publisher.QueueEmail(
            NotificationEmail.Of(new StudentEnrolledEmail(
                recipient.DisplayName,
                payload.CourseId,
                payload.CourseTitle,
                Math.Max(payload.Count, 1),
                payload.LatestStudentName ?? string.Empty,
                payload.LatestViaInvitation)),
            recipient);

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

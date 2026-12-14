using System.Text.Json;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.Notifications.Emails;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Application.Notifications.Payloads;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Notifications.Jobs.SendQuestionAnsweredEmail;

/// <summary>
/// Queues one email from the combined notification's final payload, if the student still wants email and can
/// still open the question (029 contracts/notifications.md "Email", FR-029).
/// </summary>
public sealed class SendQuestionAnsweredEmailJobHandler(
    INotificationRepository notifications,
    IRecipientDirectory recipientDirectory,
    IEnrollmentRepository enrollments,
    INotificationPublisher publisher,
    IUnitOfWork unitOfWork) : IJobHandler<SendQuestionAnsweredEmailJob>
{
    public async Task HandleAsync(SendQuestionAnsweredEmailJob job, CancellationToken cancellationToken)
    {
        var notification = await notifications.GetForUserAsync(job.NotificationId, job.UserId, cancellationToken);
        if (notification is null || notification.Type != NotificationType.QuestionAnswered)
        {
            return;
        }

        var recipients = await recipientDirectory.GetActiveRecipientsAsync([job.UserId], cancellationToken);
        var recipient = recipients.FirstOrDefault();
        if (recipient is null || !recipient.EmailNotificationsEnabled)
        {
            return;
        }

        var payload = JsonSerializer.Deserialize<QuestionAnsweredPayload>(
            notification.PayloadJson,
            NotificationPayloads.JsonOptions);
        if (payload is null || !await IsEnrolledAsync(payload, job.UserId, cancellationToken))
        {
            return;
        }

        publisher.QueueEmail(
            NotificationEmail.Of(new QuestionAnsweredEmail(
                recipient.DisplayName,
                payload.CourseId,
                payload.CourseTitle,
                payload.QuestionId,
                Math.Max(payload.Count, 1))),
            recipient);

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<bool> IsEnrolledAsync(
        QuestionAnsweredPayload payload,
        Guid studentId,
        CancellationToken cancellationToken)
    {
        var enrollment = await enrollments.GetByCourseAndStudentAsync(
            payload.CourseId,
            studentId,
            cancellationToken);

        return enrollment is { Status: EnrollmentStatus.Active };
    }
}

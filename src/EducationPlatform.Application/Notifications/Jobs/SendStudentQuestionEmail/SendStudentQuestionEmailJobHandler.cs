using System.Text.Json;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Notifications.Emails;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Application.Notifications.Payloads;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Notifications.Jobs.SendStudentQuestionEmail;

/// <summary>
/// Queues one email from the combined notification's final payload, if the teacher still wants email and
/// there is still something for them to read (029 contracts/notifications.md "Email", FR-029).
/// </summary>
public sealed class SendStudentQuestionEmailJobHandler(
    INotificationRepository notifications,
    IRecipientDirectory recipientDirectory,
    ICourseRepository courses,
    ICourseQuestionRepository questions,
    INotificationPublisher publisher,
    IUnitOfWork unitOfWork) : IJobHandler<SendStudentQuestionEmailJob>
{
    public async Task HandleAsync(SendStudentQuestionEmailJob job, CancellationToken cancellationToken)
    {
        var notification = await notifications.GetForUserAsync(job.NotificationId, job.UserId, cancellationToken);
        if (notification is null || notification.Type != NotificationType.StudentQuestion)
        {
            return;
        }

        var recipients = await recipientDirectory.GetActiveRecipientsAsync([job.UserId], cancellationToken);
        var recipient = recipients.FirstOrDefault();
        if (recipient is null || !recipient.EmailNotificationsEnabled)
        {
            return;
        }

        var payload = JsonSerializer.Deserialize<StudentQuestionPayload>(
            notification.PayloadJson,
            NotificationPayloads.JsonOptions);
        if (payload is null || !await IsStillDueAsync(payload, job.UserId, cancellationToken))
        {
            return;
        }

        publisher.QueueEmail(
            NotificationEmail.Of(new StudentQuestionEmail(
                recipient.DisplayName,
                payload.CourseId,
                payload.CourseTitle,
                Math.Max(payload.Count, 1),
                payload.LatestStudentName ?? string.Empty,
                payload.LatestIsFollowUp,
                payload.LatestQuestionId)),
            recipient);

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>The teacher still owns the course, and the questions weren't all deleted meanwhile.</summary>
    private async Task<bool> IsStillDueAsync(
        StudentQuestionPayload payload,
        Guid teacherId,
        CancellationToken cancellationToken)
    {
        var course = await courses.GetByIdAsync(payload.CourseId, cancellationToken);
        if (course?.TeacherId != teacherId)
        {
            return false;
        }

        return await questions.GetItemAsync(payload.CourseId, payload.LatestQuestionId, cancellationToken) is not null ||
               await questions.CountWaitingInCourseAsync(payload.CourseId, cancellationToken) > 0;
    }
}

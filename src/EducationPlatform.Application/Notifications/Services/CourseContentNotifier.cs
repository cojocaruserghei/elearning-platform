using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.Notifications.Emails;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Application.Notifications.Jobs.SendMaterialAddedEmail;
using EducationPlatform.Application.Notifications.Payloads;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Notifications.Services;

/// <summary>Builds the three course-content requests of research R7.</summary>
public sealed class CourseContentNotifier(
    IEnrollmentRepository enrollments,
    INotificationPublisher publisher) : ICourseContentNotifier
{
    public static string MaterialAddedCombineKey(Guid courseId) => $"material-added:{courseId:D}";

    public async Task MaterialAddedAsync(Course course, CourseMaterial material, CancellationToken cancellationToken)
    {
        var students = await enrollments.GetActiveStudentIdsAsync(course.Id, cancellationToken);
        if (students.Count == 0)
        {
            return;
        }

        // No email at publish time: the follow-up emails the combined count once the 5-minute window
        // closes (011 research R7).
        await publisher.PublishAsync(
            new NotificationRequest(
                NotificationType.MaterialAdded,
                students,
                MaterialAddedPayload.Create(course.Id, course.Title, 1, material.DisplayName),
                Email: null,
                CombineKey: MaterialAddedCombineKey(course.Id),
                AfterCombineWindow: NotificationFollowUp.Of(
                    notification => new SendMaterialAddedEmailJob(notification.Id, notification.UserId))),
            cancellationToken);
    }

    public Task MaterialRejectedAsync(Course course, CourseMaterial material, CancellationToken cancellationToken)
    {
        var payload = CourseContentPayload.Create(course.Id, course.Title, material.FileName);

        return publisher.PublishAsync(
            new NotificationRequest(
                NotificationType.MaterialRejected,
                [material.UploadedById],
                payload,
                recipient => NotificationEmail.Of(new MaterialRejectedEmail(
                    recipient.DisplayName,
                    payload.CourseId,
                    payload.CourseTitle,
                    payload.ItemTitle))),
            cancellationToken);
    }

    public async Task FaqUpdatedAsync(Course course, CourseFaqItem item, CancellationToken cancellationToken)
    {
        var students = await enrollments.GetActiveStudentIdsAsync(course.Id, cancellationToken);
        if (students.Count == 0)
        {
            return;
        }

        var payload = CourseContentPayload.Create(course.Id, course.Title, item.Question);

        await publisher.PublishAsync(
            new NotificationRequest(
                NotificationType.FaqUpdated,
                students,
                payload,
                recipient => NotificationEmail.Of(new FaqUpdatedEmail(
                    recipient.DisplayName,
                    payload.CourseId,
                    payload.CourseTitle,
                    payload.ItemTitle))),
            cancellationToken);
    }
}

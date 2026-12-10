using EducationPlatform.Application.Notifications.Emails;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Application.Notifications.Payloads;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Notifications.Services;

/// <summary>
/// 027 research R5: "course assigned to you" for the new teacher and "course reassigned" for the former one. The
/// publisher skips deactivated users and checks each one's email preference and language.
/// </summary>
public sealed class CourseTeacherNotifier(INotificationPublisher publisher) : ICourseTeacherNotifier
{
    public async Task TeacherChangedAsync(
        Course course,
        Guid previousTeacherId,
        CancellationToken cancellationToken)
    {
        var payload = new CourseTeacherChangedPayload(course.Id, course.Title);

        await publisher.PublishAsync(
            new NotificationRequest(
                NotificationType.CourseAssigned,
                [course.TeacherId],
                payload,
                recipient => NotificationEmail.Of(
                    new CourseAssignedEmail(recipient.DisplayName, payload.CourseId, payload.CourseTitle))),
            cancellationToken);

        await publisher.PublishAsync(
            new NotificationRequest(
                NotificationType.CourseUnassigned,
                [previousTeacherId],
                payload,
                recipient => NotificationEmail.Of(
                    new CourseUnassignedEmail(recipient.DisplayName, payload.CourseId, payload.CourseTitle))),
            cancellationToken);
    }
}

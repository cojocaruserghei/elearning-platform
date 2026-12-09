using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Application.Notifications.Jobs.SendStudentEnrolledEmail;
using EducationPlatform.Application.Notifications.Payloads;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Notifications.Services;

/// <summary>025 research R2–R5: one combinable notification for the course's teacher, emailed after the window.</summary>
public sealed class EnrollmentNotifier(INotificationPublisher publisher) : IEnrollmentNotifier
{
    public static string StudentEnrolledCombineKey(Guid courseId) => $"student-enrolled:{courseId:D}";

    public Task StudentEnrolledAsync(
        Course course,
        string? studentName,
        bool viaInvitation,
        CancellationToken cancellationToken) =>
        // No email at publish time: the follow-up emails the combined notification once its 5-minute
        // window closes (research R5). The publisher skips a deactivated teacher.
        publisher.PublishAsync(
            new NotificationRequest(
                NotificationType.StudentEnrolled,
                [course.TeacherId],
                StudentEnrolledPayload.Create(course.Id, course.Title, studentName, viaInvitation),
                Email: null,
                CombineKey: StudentEnrolledCombineKey(course.Id),
                AfterCombineWindow: NotificationFollowUp.Of(
                    notification => new SendStudentEnrolledEmailJob(notification.Id, notification.UserId))),
            cancellationToken);
}

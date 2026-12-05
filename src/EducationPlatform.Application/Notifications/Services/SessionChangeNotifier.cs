using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.Notifications.Emails;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Application.Notifications.Payloads;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Notifications.Services;

/// <summary>Publishes the three session-change types to the course's Active students (US3).</summary>
public sealed class SessionChangeNotifier(
    IEnrollmentRepository enrollments,
    INotificationPublisher publisher) : ISessionChangeNotifier
{
    public Task SessionScheduledAsync(Course course, CourseSession session, CancellationToken cancellationToken)
    {
        var payload = SessionChangedPayload.Scheduled(
            course.Id, course.Title, session.Id, session.Title, session.StartsAt, session.EndsAt, session.Description);

        return PublishAsync(
            course.Id,
            NotificationType.SessionScheduled,
            payload,
            recipient => NotificationEmail.Of(new SessionScheduledEmail(
                recipient.DisplayName,
                payload.CourseId,
                payload.CourseTitle,
                payload.SessionTitle,
                EmailTimes.DateTime(payload.StartsAt),
                EmailTimes.End(payload.StartsAt, payload.EndsAt),
                payload.Description)),
            cancellationToken);
    }

    public Task SessionRescheduledAsync(
        Course course,
        CourseSession session,
        DateTimeOffset previousStartsAt,
        DateTimeOffset previousEndsAt,
        string? reason,
        CancellationToken cancellationToken)
    {
        var payload = SessionChangedPayload.Rescheduled(
            course.Id, course.Title, session.Id, session.Title, session.StartsAt, session.EndsAt,
            previousStartsAt, previousEndsAt, reason);

        return PublishAsync(
            course.Id,
            NotificationType.SessionRescheduled,
            payload,
            recipient => NotificationEmail.Of(new SessionRescheduledEmail(
                recipient.DisplayName,
                payload.CourseId,
                payload.CourseTitle,
                payload.SessionTitle,
                EmailTimes.DateTime(payload.StartsAt),
                EmailTimes.End(payload.StartsAt, payload.EndsAt),
                EmailTimes.DateTime(previousStartsAt),
                payload.Reason)),
            cancellationToken);
    }

    public Task SessionCancelledAsync(
        Course course,
        CourseSession session,
        string? reason,
        CancellationToken cancellationToken)
    {
        var payload = SessionChangedPayload.Cancelled(
            course.Id, course.Title, session.Id, session.Title, session.StartsAt, session.EndsAt, reason);

        return PublishAsync(
            course.Id,
            NotificationType.SessionCancelled,
            payload,
            recipient => NotificationEmail.Of(new SessionCancelledEmail(
                recipient.DisplayName,
                payload.CourseId,
                payload.CourseTitle,
                payload.SessionTitle,
                EmailTimes.DateTime(payload.StartsAt),
                EmailTimes.End(payload.StartsAt, payload.EndsAt),
                payload.Reason)),
            cancellationToken);
    }

    private async Task PublishAsync(
        Guid courseId,
        NotificationType type,
        SessionChangedPayload payload,
        Func<Recipient, NotificationEmail> email,
        CancellationToken cancellationToken)
    {
        var students = await enrollments.GetActiveStudentIdsAsync(courseId, cancellationToken);
        if (students.Count == 0)
        {
            return;
        }

        await publisher.PublishAsync(new NotificationRequest(type, students, payload, email), cancellationToken);
    }
}

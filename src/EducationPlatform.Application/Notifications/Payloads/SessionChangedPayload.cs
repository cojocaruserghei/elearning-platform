namespace EducationPlatform.Application.Notifications.Payloads;

/// <summary>
/// <c>SessionScheduled</c>, <c>SessionRescheduled</c> and <c>SessionCancelled</c> (data-model.md
/// "Payloads"). Previous times are set for a reschedule only; the description for a create only; the
/// reason for a reschedule or cancel.
/// </summary>
public sealed record SessionChangedPayload(
    Guid CourseId,
    string CourseTitle,
    Guid SessionId,
    string SessionTitle,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    DateTimeOffset? PreviousStartsAt = null,
    DateTimeOffset? PreviousEndsAt = null,
    string? Description = null,
    string? Reason = null)
{
    public const int DescriptionMaxLength = 280;
    public const int ReasonMaxLength = 500;

    public static SessionChangedPayload Scheduled(
        Guid courseId, string courseTitle, Guid sessionId, string sessionTitle,
        DateTimeOffset startsAt, DateTimeOffset endsAt, string? description) =>
        new(courseId, courseTitle, sessionId, sessionTitle, startsAt, endsAt,
            Description: NotificationPayloads.Cut(description, DescriptionMaxLength));

    public static SessionChangedPayload Rescheduled(
        Guid courseId, string courseTitle, Guid sessionId, string sessionTitle,
        DateTimeOffset startsAt, DateTimeOffset endsAt,
        DateTimeOffset previousStartsAt, DateTimeOffset previousEndsAt, string? reason) =>
        new(courseId, courseTitle, sessionId, sessionTitle, startsAt, endsAt,
            previousStartsAt, previousEndsAt, Reason: NotificationPayloads.Cut(reason, ReasonMaxLength));

    public static SessionChangedPayload Cancelled(
        Guid courseId, string courseTitle, Guid sessionId, string sessionTitle,
        DateTimeOffset startsAt, DateTimeOffset endsAt, string? reason) =>
        new(courseId, courseTitle, sessionId, sessionTitle, startsAt, endsAt,
            Reason: NotificationPayloads.Cut(reason, ReasonMaxLength));
}

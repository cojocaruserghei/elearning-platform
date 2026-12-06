using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Notifications;

/// <summary>
/// What to publish (contracts/notification-publisher.md). <paramref name="Payload"/> is a record from
/// <c>Notifications/Payloads</c>. <paramref name="Email"/> is null for in-app only.
/// <paramref name="CombineKey"/> is for combinable types (FR-008); <paramref name="DedupKey"/> for the
/// digest. <paramref name="AfterCombineWindow"/> needs a combine key: it is scheduled for the end of the
/// window of each new notification, for example to email the combined result (012 research R7).
/// </summary>
public sealed record NotificationRequest(
    NotificationType Type,
    IReadOnlyCollection<Guid> RecipientIds,
    object Payload,
    Func<Recipient, NotificationEmail>? Email = null,
    string? CombineKey = null,
    Func<Recipient, string>? DedupKey = null,
    NotificationFollowUp? AfterCombineWindow = null);

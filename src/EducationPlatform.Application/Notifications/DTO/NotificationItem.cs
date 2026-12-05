using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Notifications.DTO;

/// <summary>One notification as the inbox shows it; the payload stays the stored JSON object.</summary>
public sealed record NotificationItem(
    Guid Id,
    NotificationType Type,
    string PayloadJson,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReadAt);

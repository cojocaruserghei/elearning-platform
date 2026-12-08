namespace EducationPlatform.Application.Notifications.DTO;

/// <summary>A notification to push (022), with its recipient, who is the only user it is sent to.</summary>
public sealed record RealtimeNotification(Guid UserId, NotificationItem Notification);

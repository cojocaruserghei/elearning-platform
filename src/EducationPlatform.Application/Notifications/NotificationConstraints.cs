namespace EducationPlatform.Application.Notifications;

/// <summary>Database names the notification use cases react to.</summary>
public static class NotificationConstraints
{
    /// <summary>The unique index on <c>Notification.DedupKey</c> (one digest per user per day, FR-003).</summary>
    public const string DedupKeyIndex = "IX_Notifications_DedupKey";

    /// <summary>The primary key of <c>NotificationPreferences</c>: one row per user.</summary>
    public const string PreferencesPrimaryKey = "PK_NotificationPreferences";
}

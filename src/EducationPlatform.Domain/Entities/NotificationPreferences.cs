namespace EducationPlatform.Domain.Entities;

/// <summary>
/// A user's notification choices (spec 011 data-model.md). No row means optional emails are on; a row
/// is created on the first change.
/// </summary>
public sealed class NotificationPreferences
{
    private NotificationPreferences()
    {
    }

    public Guid UserId { get; private set; }

    public bool EmailNotificationsEnabled { get; private set; }

    /// <summary>When the choice was last made (privacy checklist CHK002).</summary>
    public DateTimeOffset UpdatedAt { get; private set; }

    public static NotificationPreferences Create(Guid userId, bool emailNotificationsEnabled, DateTimeOffset now)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("Preferences need a user.", nameof(userId));
        }

        return new NotificationPreferences
        {
            UserId = userId,
            EmailNotificationsEnabled = emailNotificationsEnabled,
            UpdatedAt = now
        };
    }

    /// <summary>Sets the choice and its time, even when the value doesn't change (confirmed again).</summary>
    public void SetEmailNotifications(bool enabled, DateTimeOffset now)
    {
        EmailNotificationsEnabled = enabled;
        UpdatedAt = now;
    }
}

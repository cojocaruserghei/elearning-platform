namespace EducationPlatform.Application.Notifications;

/// <summary>
/// An active user who can receive notifications (data-model.md). <see cref="PreferredLanguage"/> is
/// null until 014 adds it; <see cref="EmailNotificationsEnabled"/> is true when the user never chose.
/// </summary>
public sealed record Recipient(
    Guid UserId,
    string Email,
    string DisplayName,
    string? PreferredLanguage,
    bool EmailNotificationsEnabled);

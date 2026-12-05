namespace EducationPlatform.Application.Notifications.UseCases.Queries.GetNotificationPreferences;

/// <summary><paramref name="UpdatedAt"/> is null when the user never changed the choice.</summary>
public sealed record GetNotificationPreferencesResult(
    bool EmailNotificationsEnabled,
    DateTimeOffset? UpdatedAt,
    GetNotificationPreferencesError? Error)
{
    public bool Succeeded => Error is null;

    public static GetNotificationPreferencesResult Success(bool emailNotificationsEnabled, DateTimeOffset? updatedAt) =>
        new(emailNotificationsEnabled, updatedAt, null);

    public static GetNotificationPreferencesResult Failure(GetNotificationPreferencesError error) =>
        new(false, null, error);
}

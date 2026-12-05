namespace EducationPlatform.Api.Endpoints.Notifications.DTO;

/// <summary><paramref name="UpdatedAt"/> is null when the user never changed the choice.</summary>
public sealed record NotificationPreferencesResponse(bool EmailNotificationsEnabled, DateTimeOffset? UpdatedAt);

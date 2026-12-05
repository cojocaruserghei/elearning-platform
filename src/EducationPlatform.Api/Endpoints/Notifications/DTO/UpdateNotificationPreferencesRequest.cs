namespace EducationPlatform.Api.Endpoints.Notifications.DTO;

public sealed class UpdateNotificationPreferencesRequest
{
    /// <summary>Required; nullable so a missing field is a 400 rather than <c>false</c>.</summary>
    public bool? EmailNotificationsEnabled { get; set; }
}

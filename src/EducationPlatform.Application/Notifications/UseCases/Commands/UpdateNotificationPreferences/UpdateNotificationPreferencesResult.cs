namespace EducationPlatform.Application.Notifications.UseCases.Commands.UpdateNotificationPreferences;

public sealed record UpdateNotificationPreferencesResult(UpdateNotificationPreferencesError? Error)
{
    public bool Succeeded => Error is null;

    public static UpdateNotificationPreferencesResult Success() => new((UpdateNotificationPreferencesError?)null);

    public static UpdateNotificationPreferencesResult Failure(UpdateNotificationPreferencesError error) => new(error);
}

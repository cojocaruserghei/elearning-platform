using MediatR;

namespace EducationPlatform.Application.Notifications.UseCases.Commands.UpdateNotificationPreferences;

/// <summary><paramref name="EmailNotificationsEnabled"/> is required; null means the client left it out.</summary>
public sealed record UpdateNotificationPreferencesCommand(bool? EmailNotificationsEnabled)
    : IRequest<UpdateNotificationPreferencesResult>;

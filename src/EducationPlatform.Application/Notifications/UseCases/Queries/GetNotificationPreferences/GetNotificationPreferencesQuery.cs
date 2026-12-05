using MediatR;

namespace EducationPlatform.Application.Notifications.UseCases.Queries.GetNotificationPreferences;

public sealed record GetNotificationPreferencesQuery : IRequest<GetNotificationPreferencesResult>;

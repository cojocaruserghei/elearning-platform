using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Notifications.Interfaces;
using MediatR;

namespace EducationPlatform.Application.Notifications.UseCases.Queries.GetNotificationPreferences;

/// <summary>US4: the caller's email choice. No row means on, never changed.</summary>
public sealed class GetNotificationPreferencesQueryHandler(
    ICurrentUser currentUser,
    INotificationPreferencesRepository preferences)
    : IRequestHandler<GetNotificationPreferencesQuery, GetNotificationPreferencesResult>
{
    public async Task<GetNotificationPreferencesResult> Handle(
        GetNotificationPreferencesQuery request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return GetNotificationPreferencesResult.Failure(GetNotificationPreferencesError.Forbidden);
        }

        var row = await preferences.GetAsync(currentUser.UserId.Value, cancellationToken);

        return row is null
            ? GetNotificationPreferencesResult.Success(true, null)
            : GetNotificationPreferencesResult.Success(row.EmailNotificationsEnabled, row.UpdatedAt);
    }
}

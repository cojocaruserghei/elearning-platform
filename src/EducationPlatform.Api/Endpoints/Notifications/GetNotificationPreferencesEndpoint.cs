using EducationPlatform.Api.Endpoints.Notifications.DTO;
using EducationPlatform.Application.Notifications.UseCases.Queries.GetNotificationPreferences;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Notifications;

/// <summary>011 US4: the caller's email choice.</summary>
public sealed class GetNotificationPreferencesEndpoint(ISender sender)
    : EndpointWithoutRequest<NotificationPreferencesResponse>
{
    public override void Configure()
    {
        Get("/api/me/notification-preferences");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await sender.Send(new GetNotificationPreferencesQuery(), ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case GetNotificationPreferencesError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                default:
                    throw new InvalidOperationException($"Unexpected preferences error: {result.Error}");
            }
        }

        await Send.OkAsync(new NotificationPreferencesResponse(result.EmailNotificationsEnabled, result.UpdatedAt), ct);
    }
}

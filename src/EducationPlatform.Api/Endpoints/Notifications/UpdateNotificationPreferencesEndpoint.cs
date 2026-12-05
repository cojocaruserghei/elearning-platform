using EducationPlatform.Api.Endpoints.Notifications.DTO;
using EducationPlatform.Application.Notifications.UseCases.Commands.UpdateNotificationPreferences;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Notifications;

/// <summary>011 US4: 204 when saved; 400 when <c>emailNotificationsEnabled</c> is missing.</summary>
public sealed class UpdateNotificationPreferencesEndpoint(ISender sender)
    : Endpoint<UpdateNotificationPreferencesRequest>
{
    public override void Configure()
    {
        Put("/api/me/notification-preferences");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(UpdateNotificationPreferencesRequest req, CancellationToken ct)
    {
        var result = await sender.Send(new UpdateNotificationPreferencesCommand(req.EmailNotificationsEnabled), ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case UpdateNotificationPreferencesError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                default:
                    throw new InvalidOperationException($"Unexpected preferences error: {result.Error}");
            }
        }

        await Send.NoContentAsync(ct);
    }
}

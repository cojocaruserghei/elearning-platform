using EducationPlatform.Application.Notifications.UseCases.Commands.MarkNotificationRead;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Notifications;

/// <summary>011 US1: 204 when marked or already read; 404 for an unknown ID or another user's.</summary>
public sealed class MarkNotificationReadEndpoint(ISender sender) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Post("/api/me/notifications/{id:guid}/read");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await sender.Send(new MarkNotificationReadCommand(Route<Guid>("id")), ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case MarkNotificationReadError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                case MarkNotificationReadError.NotFound:
                    await Send.NotFoundAsync(ct);
                    return;

                default:
                    throw new InvalidOperationException($"Unexpected mark read error: {result.Error}");
            }
        }

        await Send.NoContentAsync(ct);
    }
}

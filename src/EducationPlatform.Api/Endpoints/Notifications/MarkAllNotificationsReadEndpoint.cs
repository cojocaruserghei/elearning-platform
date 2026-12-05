using EducationPlatform.Application.Notifications.UseCases.Commands.MarkAllNotificationsRead;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Notifications;

/// <summary>011 US1: marks every unread notification of the caller read.</summary>
public sealed class MarkAllNotificationsReadEndpoint(ISender sender) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Post("/api/me/notifications/read-all");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await sender.Send(new MarkAllNotificationsReadCommand(), ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case MarkAllNotificationsReadError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                default:
                    throw new InvalidOperationException($"Unexpected mark all read error: {result.Error}");
            }
        }

        await Send.NoContentAsync(ct);
    }
}

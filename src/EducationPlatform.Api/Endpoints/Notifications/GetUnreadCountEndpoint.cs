using EducationPlatform.Api.Endpoints.Notifications.DTO;
using EducationPlatform.Application.Notifications.UseCases.Queries.GetUnreadCount;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Notifications;

/// <summary>011 US1: the exact unread count; the client shows "99+" above 99.</summary>
public sealed class GetUnreadCountEndpoint(ISender sender)
    : EndpointWithoutRequest<UnreadCountResponse>
{
    public override void Configure()
    {
        Get("/api/me/notifications/unread-count");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await sender.Send(new GetUnreadCountQuery(), ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case GetUnreadCountError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                default:
                    throw new InvalidOperationException($"Unexpected unread count error: {result.Error}");
            }
        }

        await Send.OkAsync(new UnreadCountResponse(result.Count!.Value), ct);
    }
}

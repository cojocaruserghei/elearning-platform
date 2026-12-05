using System.Text.Json;
using EducationPlatform.Api.Endpoints.Notifications.DTO;
using EducationPlatform.Application.Notifications.UseCases.Queries.GetMyNotifications;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Notifications;

/// <summary>011 US1: the caller's notifications, newest first.</summary>
public sealed class GetMyNotificationsEndpoint(ISender sender)
    : Endpoint<GetMyNotificationsRequest, GetMyNotificationsResponse>
{
    public override void Configure()
    {
        Get("/api/me/notifications");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(GetMyNotificationsRequest request, CancellationToken ct)
    {
        var result = await sender.Send(
            new GetMyNotificationsQuery(request.PageNumber, request.PageSize),
            ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case GetMyNotificationsError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                default:
                    throw new InvalidOperationException($"Unexpected notifications error: {result.Error}");
            }
        }

        var response = new GetMyNotificationsResponse(
            result.Items!.Select(item => new NotificationResponse(
                item.Id,
                item.Type.ToString(),
                ToJson(item.PayloadJson),
                item.CreatedAt,
                item.ReadAt)).ToList(),
            result.TotalCount,
            result.PageNumber,
            result.PageSize,
            result.TotalPages);

        await Send.OkAsync(response, ct);
    }

    private static JsonElement ToJson(string payloadJson)
    {
        using var document = JsonDocument.Parse(payloadJson);
        return document.RootElement.Clone();
    }
}

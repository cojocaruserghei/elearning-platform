using System.Text.Json;
using EducationPlatform.Api.Endpoints.Notifications.DTO;
using EducationPlatform.Api.Hubs;
using EducationPlatform.Application.Notifications.DTO;
using EducationPlatform.Application.Notifications.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace EducationPlatform.Api.Services;

/// <summary>
/// 022: sends notification changes to <c>Clients.User</c>, with the same body as the list endpoint. Best
/// effort: a failed send is logged with the ids only and never fails the caller.
/// </summary>
public sealed class SignalRNotificationRealtime(
    IHubContext<NotificationsHub> hubContext,
    ILogger<SignalRNotificationRealtime> logger)
    : INotificationRealtime
{
    public Task NotificationsCreatedAsync(
        IReadOnlyCollection<RealtimeNotification> notifications,
        CancellationToken cancellationToken = default) =>
        SendEachAsync("NotificationReceived", notifications, cancellationToken);

    public Task NotificationsUpdatedAsync(
        IReadOnlyCollection<RealtimeNotification> notifications,
        CancellationToken cancellationToken = default) =>
        SendEachAsync("NotificationUpdated", notifications, cancellationToken);

    public async Task ReadStateChangedAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        try
        {
            await hubContext.Clients.User(userId.ToString()).SendAsync("NotificationsRead", cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "Could not send the read signal to user {UserId}.", userId);
        }
    }

    private async Task SendEachAsync(
        string method,
        IReadOnlyCollection<RealtimeNotification> notifications,
        CancellationToken cancellationToken)
    {
        foreach (var (userId, item) in notifications)
        {
            try
            {
                await hubContext.Clients
                    .User(userId.ToString())
                    .SendAsync(method, ToResponse(item), cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogWarning(exception, "Could not push notification {NotificationId}.", item.Id);
            }
        }
    }

    private static NotificationResponse ToResponse(NotificationItem item)
    {
        using var document = JsonDocument.Parse(item.PayloadJson);

        return new NotificationResponse(
            item.Id,
            item.Type.ToString(),
            document.RootElement.Clone(),
            item.CreatedAt,
            item.ReadAt);
    }
}

using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Notifications.DTO;
using EducationPlatform.Application.Notifications.Interfaces;
using MediatR;

namespace EducationPlatform.Application.Notifications.UseCases.Queries.GetMyNotifications;

/// <summary>US1: the caller's own notifications, newest first (research R11).</summary>
public sealed class GetMyNotificationsQueryHandler(
    ICurrentUser currentUser,
    INotificationRepository notifications)
    : IRequestHandler<GetMyNotificationsQuery, GetMyNotificationsResult>
{
    public async Task<GetMyNotificationsResult> Handle(
        GetMyNotificationsQuery request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return GetMyNotificationsResult.Failure(GetMyNotificationsError.Forbidden);
        }

        var (items, totalCount) = await notifications.GetPageForUserAsync(
            currentUser.UserId.Value,
            request.PageNumber,
            request.PageSize,
            cancellationToken);

        return GetMyNotificationsResult.Success(
            items.Select(notification => new NotificationItem(
                notification.Id,
                notification.Type,
                notification.PayloadJson,
                notification.CreatedAt,
                notification.ReadAt)).ToList(),
            totalCount,
            request.PageNumber,
            request.PageSize);
    }
}

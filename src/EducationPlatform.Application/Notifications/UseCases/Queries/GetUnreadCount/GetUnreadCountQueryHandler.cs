using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Notifications.Interfaces;
using MediatR;

namespace EducationPlatform.Application.Notifications.UseCases.Queries.GetUnreadCount;

/// <summary>US1: the exact number of the caller's unread notifications.</summary>
public sealed class GetUnreadCountQueryHandler(
    ICurrentUser currentUser,
    INotificationRepository notifications)
    : IRequestHandler<GetUnreadCountQuery, GetUnreadCountResult>
{
    public async Task<GetUnreadCountResult> Handle(
        GetUnreadCountQuery request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return GetUnreadCountResult.Failure(GetUnreadCountError.Forbidden);
        }

        return GetUnreadCountResult.Success(
            await notifications.CountUnreadAsync(currentUser.UserId.Value, cancellationToken));
    }
}

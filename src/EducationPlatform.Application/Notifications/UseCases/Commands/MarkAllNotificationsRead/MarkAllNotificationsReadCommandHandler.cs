using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Notifications.Interfaces;
using MediatR;

namespace EducationPlatform.Application.Notifications.UseCases.Commands.MarkAllNotificationsRead;

/// <summary>US1: marks every unread notification of the caller read, possibly none.</summary>
public sealed class MarkAllNotificationsReadCommandHandler(
    ICurrentUser currentUser,
    INotificationRepository notifications,
    INotificationRealtime realtime,
    TimeProvider timeProvider)
    : IRequestHandler<MarkAllNotificationsReadCommand, MarkAllNotificationsReadResult>
{
    public async Task<MarkAllNotificationsReadResult> Handle(
        MarkAllNotificationsReadCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return MarkAllNotificationsReadResult.Failure(MarkAllNotificationsReadError.Forbidden);
        }

        var marked = await notifications.MarkAllReadAsync(
            currentUser.UserId.Value,
            timeProvider.GetUtcNow(),
            cancellationToken);

        if (marked > 0)
        {
            // 022: the user's other tabs and devices refresh their count.
            await realtime.ReadStateChangedAsync(currentUser.UserId.Value, cancellationToken);
        }

        return MarkAllNotificationsReadResult.Success(marked);
    }
}

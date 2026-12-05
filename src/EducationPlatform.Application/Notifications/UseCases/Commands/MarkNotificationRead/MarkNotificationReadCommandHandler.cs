using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Notifications.Interfaces;
using MediatR;

namespace EducationPlatform.Application.Notifications.UseCases.Commands.MarkNotificationRead;

/// <summary>
/// US1: marks one of the caller's notifications read. Already read is a success; another user's
/// notification is <see cref="MarkNotificationReadError.NotFound"/> (research R11).
/// </summary>
public sealed class MarkNotificationReadCommandHandler(
    ICurrentUser currentUser,
    INotificationRepository notifications,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<MarkNotificationReadCommand, MarkNotificationReadResult>
{
    public async Task<MarkNotificationReadResult> Handle(
        MarkNotificationReadCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return MarkNotificationReadResult.Failure(MarkNotificationReadError.Forbidden);
        }

        var notification = await notifications.GetForUserAsync(
            request.NotificationId,
            currentUser.UserId.Value,
            cancellationToken);

        if (notification is null)
        {
            return MarkNotificationReadResult.Failure(MarkNotificationReadError.NotFound);
        }

        if (!notification.IsRead)
        {
            notification.MarkRead(timeProvider.GetUtcNow());
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return MarkNotificationReadResult.Success();
    }
}

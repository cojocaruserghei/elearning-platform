using MediatR;

namespace EducationPlatform.Application.Notifications.UseCases.Commands.MarkNotificationRead;

public sealed record MarkNotificationReadCommand(Guid NotificationId) : IRequest<MarkNotificationReadResult>;

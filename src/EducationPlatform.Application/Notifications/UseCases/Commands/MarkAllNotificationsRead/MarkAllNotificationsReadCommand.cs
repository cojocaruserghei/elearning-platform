using MediatR;

namespace EducationPlatform.Application.Notifications.UseCases.Commands.MarkAllNotificationsRead;

public sealed record MarkAllNotificationsReadCommand : IRequest<MarkAllNotificationsReadResult>;

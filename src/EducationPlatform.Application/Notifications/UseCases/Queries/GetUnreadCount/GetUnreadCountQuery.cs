using MediatR;

namespace EducationPlatform.Application.Notifications.UseCases.Queries.GetUnreadCount;

public sealed record GetUnreadCountQuery : IRequest<GetUnreadCountResult>;

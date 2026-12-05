using MediatR;

namespace EducationPlatform.Application.Notifications.UseCases.Queries.GetMyNotifications;

public sealed record GetMyNotificationsQuery(int PageNumber = 1, int PageSize = 20)
    : IRequest<GetMyNotificationsResult>;

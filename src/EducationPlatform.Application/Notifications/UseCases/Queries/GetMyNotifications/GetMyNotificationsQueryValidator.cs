using FluentValidation;

namespace EducationPlatform.Application.Notifications.UseCases.Queries.GetMyNotifications;

/// <summary>contracts/notifications-api.md: <c>pageNumber</c> at least 1, <c>pageSize</c> 1–50.</summary>
public sealed class GetMyNotificationsQueryValidator : AbstractValidator<GetMyNotificationsQuery>
{
    public const int MaxPageSize = 50;

    public GetMyNotificationsQueryValidator()
    {
        RuleFor(query => query.PageNumber)
            .GreaterThan(0);

        RuleFor(query => query.PageSize)
            .InclusiveBetween(1, MaxPageSize);
    }
}

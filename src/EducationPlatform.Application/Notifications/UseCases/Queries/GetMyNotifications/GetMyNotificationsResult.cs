using EducationPlatform.Application.Notifications.DTO;

namespace EducationPlatform.Application.Notifications.UseCases.Queries.GetMyNotifications;

public sealed record GetMyNotificationsResult(
    IReadOnlyList<NotificationItem>? Items,
    int TotalCount,
    int PageNumber,
    int PageSize,
    GetMyNotificationsError? Error)
{
    public bool Succeeded => Items is not null;

    public int TotalPages =>
        PageSize == 0 ? 0 : (int)Math.Ceiling((double)TotalCount / PageSize);

    public static GetMyNotificationsResult Success(
        IReadOnlyList<NotificationItem> items, int totalCount, int pageNumber, int pageSize) =>
        new(items, totalCount, pageNumber, pageSize, null);

    public static GetMyNotificationsResult Failure(GetMyNotificationsError error) =>
        new(null, 0, 0, 0, error);
}

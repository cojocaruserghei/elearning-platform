namespace EducationPlatform.Api.Endpoints.Notifications.DTO;

public sealed record GetMyNotificationsResponse(
    IReadOnlyList<NotificationResponse> Items,
    int TotalCount,
    int PageNumber,
    int PageSize,
    int TotalPages);

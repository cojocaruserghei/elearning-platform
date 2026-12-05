namespace EducationPlatform.Api.Endpoints.Notifications.DTO;

public sealed class GetMyNotificationsRequest
{
    public int PageNumber { get; set; } = 1;

    public int PageSize { get; set; } = 20;
}

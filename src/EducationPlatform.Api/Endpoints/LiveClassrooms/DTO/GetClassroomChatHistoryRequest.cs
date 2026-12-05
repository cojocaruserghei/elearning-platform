namespace EducationPlatform.Api.Endpoints.LiveClassrooms.DTO;

public sealed class GetClassroomChatHistoryRequest
{
    public Guid ClassroomId { get; set; }

    public int PageNumber { get; set; } = 1;

    public int PageSize { get; set; } = 50;
}

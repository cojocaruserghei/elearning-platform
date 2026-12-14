namespace EducationPlatform.Api.Endpoints.LiveClassrooms.DTO;

public sealed class GetClassroomChatHistoryRequest
{
    public Guid ClassroomId { get; set; }

    public int PageNumber { get; set; } = 1;

    public int PageSize { get; set; } = 50;

    /// <summary>Asks for the page with this message instead of <see cref="PageNumber"/> (029).</summary>
    public Guid? MessageId { get; set; }
}

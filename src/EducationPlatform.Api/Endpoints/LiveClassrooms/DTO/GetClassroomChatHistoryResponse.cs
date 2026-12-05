namespace EducationPlatform.Api.Endpoints.LiveClassrooms.DTO;

public sealed record GetClassroomChatHistoryResponse(
    IReadOnlyList<ClassroomChatMessageResponse> Items,
    int TotalCount,
    int PageNumber,
    int PageSize,
    int TotalPages);

public sealed record ClassroomChatMessageResponse(
    Guid Id,
    Guid SenderId,
    string SenderDisplayName,
    string Content,
    DateTimeOffset SentAt);

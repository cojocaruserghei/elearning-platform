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
    DateTimeOffset SentAt,
    SharedMaterialCardResponse? SharedMaterial = null);

/// <summary>017 contracts/sessions-and-chat-api.md: the shared document of a message.</summary>
public sealed record SharedMaterialCardResponse(
    Guid Id,
    string FileName,
    string ContentType,
    long SizeBytes,
    string ScanStatus);

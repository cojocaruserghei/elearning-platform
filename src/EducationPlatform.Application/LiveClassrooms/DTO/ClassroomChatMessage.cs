namespace EducationPlatform.Application.LiveClassrooms.DTO;

public sealed record ClassroomChatMessage(
    Guid Id,
    Guid SenderId,
    string SenderDisplayName,
    string Content,
    DateTimeOffset SentAt);

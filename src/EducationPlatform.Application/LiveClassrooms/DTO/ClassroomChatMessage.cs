using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.LiveClassrooms.DTO;

public sealed record ClassroomChatMessage(
    Guid Id,
    Guid SenderId,
    string SenderDisplayName,
    string Content,
    DateTimeOffset SentAt)
{
    public static ClassroomChatMessage From(ClassroomMessage message) =>
        new(
            message.Id,
            message.SenderId,
            message.SenderDisplayName,
            message.Content,
            message.SentAt);
}

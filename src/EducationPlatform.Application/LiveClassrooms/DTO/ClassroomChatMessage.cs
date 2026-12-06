using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.LiveClassrooms.DTO;

/// <summary>
/// A chat message as clients see it. <see cref="SharedMaterial"/> is the shared document (017), null for a
/// text message and for a shared document deleted since.
/// </summary>
public sealed record ClassroomChatMessage(
    Guid Id,
    Guid SenderId,
    string SenderDisplayName,
    string Content,
    DateTimeOffset SentAt,
    SharedMaterialCard? SharedMaterial = null)
{
    public static ClassroomChatMessage From(ClassroomMessage message) => From(message, cards: null);

    public static ClassroomChatMessage From(
        ClassroomMessage message,
        IReadOnlyDictionary<Guid, SharedMaterialCard>? cards) =>
        new(
            message.Id,
            message.SenderId,
            message.SenderDisplayName,
            message.Content,
            message.SentAt,
            message.SharedMaterialId is { } materialId && cards is not null && cards.TryGetValue(materialId, out var card)
                ? card
                : null);

    /// <summary>Messages with the cards of their shared documents, loaded in one query.</summary>
    public static async Task<IReadOnlyList<ClassroomChatMessage>> FromAsync(
        IReadOnlyList<ClassroomMessage> messages,
        IClassroomMessageRepository repository,
        CancellationToken cancellationToken)
    {
        var materialIds = messages
            .Where(message => message.SharedMaterialId is not null)
            .Select(message => message.SharedMaterialId!.Value)
            .Distinct()
            .ToList();

        var cards = materialIds.Count == 0
            ? null
            : await repository.GetSharedMaterialCardsAsync(materialIds, cancellationToken);

        return messages.Select(message => From(message, cards)).ToList();
    }
}

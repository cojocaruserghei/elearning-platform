namespace EducationPlatform.Domain.Entities;

public sealed class ClassroomMessage
{
    private ClassroomMessage()
    {
    }

    public Guid Id { get; private set; }

    public Guid ClassroomId { get; private set; }

    public Guid SenderId { get; private set; }

    public string SenderDisplayName { get; private set; } = string.Empty;

    public const int MaxContentLength = 2000;

    /// <summary>Empty for a message that only shares a document (017 data-model.md).</summary>
    public string Content { get; private set; } = string.Empty;

    public DateTimeOffset SentAt { get; private set; }

    /// <summary>
    /// The course material shared with the message (017). Set to null when the material is deleted, so a
    /// message with neither text nor material is a shared document that is no longer available.
    /// </summary>
    public Guid? SharedMaterialId { get; private set; }

    /// <summary>A message has text, a shared material, or both.</summary>
    public static ClassroomMessage Create(
        Guid classroomId,
        Guid senderId,
        string senderDisplayName,
        string? content,
        DateTimeOffset sentAt,
        Guid? sharedMaterialId = null)
    {
        if (classroomId == Guid.Empty)
            throw new ArgumentException(
                "Classroom ID cannot be empty.",
                nameof(classroomId));

        if (senderId == Guid.Empty)
            throw new ArgumentException(
                "Sender ID cannot be empty.",
                nameof(senderId));

        ArgumentException.ThrowIfNullOrWhiteSpace(senderDisplayName);

        if (sharedMaterialId == Guid.Empty)
            throw new ArgumentException(
                "Shared material ID cannot be empty.",
                nameof(sharedMaterialId));

        var normalizedContent = content?.Trim() ?? string.Empty;

        if (normalizedContent.Length == 0 && sharedMaterialId is null)
            throw new ArgumentException(
                "A message needs text or a shared material.",
                nameof(content));

        if (normalizedContent.Length > MaxContentLength)
            throw new ArgumentException(
                "Message cannot exceed 2000 characters.",
                nameof(content));

        return new ClassroomMessage
        {
            Id = Guid.NewGuid(),
            ClassroomId = classroomId,
            SenderId = senderId,
            SenderDisplayName = senderDisplayName.Trim(),
            Content = normalizedContent,
            SentAt = sentAt,
            SharedMaterialId = sharedMaterialId
        };
    }
}

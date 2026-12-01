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

    public string Content { get; private set; } = string.Empty;

    public DateTimeOffset SentAt { get; private set; }

    public static ClassroomMessage Create(
        Guid classroomId,
        Guid senderId,
        string senderDisplayName,
        string content,
        DateTimeOffset sentAt)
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
        ArgumentException.ThrowIfNullOrWhiteSpace(content);

        var normalizedContent = content.Trim();

        if (normalizedContent.Length > 2000)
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
            SentAt = sentAt
        };
    }
}

using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Domain.Entities;

/// <summary>
/// What a question is about, as it was when the question was asked (029 FR-004, research R7). It has no
/// foreign key, so the question outlives a deleted source.
/// </summary>
public sealed class QuestionSource
{
    public const int MaxTitleLength = 300;
    public const int MaxSenderNameLength = 256;
    public const int MaxExcerptLength = 100;

    private QuestionSource()
    {
    }

    public QuestionSourceKind Kind { get; private set; }

    /// <summary>The recording, material, FAQ entry or chat message.</summary>
    public Guid ItemId { get; private set; }

    /// <summary>The session's title for a recording or a chat message, the document's name, or the FAQ question.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>A moment in a recording.</summary>
    public int? TimeSeconds { get; private set; }

    /// <summary>The chat a message belongs to.</summary>
    public Guid? ClassroomId { get; private set; }

    public string? SenderName { get; private set; }

    /// <summary>The start of a chat message.</summary>
    public string? Excerpt { get; private set; }

    public static QuestionSource ForRecording(Guid recordingId, string sessionTitle, int? timeSeconds)
    {
        if (timeSeconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(timeSeconds), "The time cannot be negative.");
        }

        var source = Create(QuestionSourceKind.Recording, recordingId, sessionTitle);
        source.TimeSeconds = timeSeconds;
        return source;
    }

    public static QuestionSource ForDocument(Guid materialId, string name) =>
        Create(QuestionSourceKind.Document, materialId, name);

    public static QuestionSource ForFaq(Guid faqItemId, string question) =>
        Create(QuestionSourceKind.Faq, faqItemId, question);

    public static QuestionSource ForChatMessage(
        Guid messageId,
        Guid classroomId,
        string sessionTitle,
        string senderName,
        string excerpt)
    {
        if (classroomId == Guid.Empty)
        {
            throw new ArgumentException("Classroom ID cannot be empty.", nameof(classroomId));
        }

        var source = Create(QuestionSourceKind.ChatMessage, messageId, sessionTitle);
        source.ClassroomId = classroomId;
        source.SenderName = Cut(senderName, MaxSenderNameLength, nameof(senderName));
        source.Excerpt = Cut(excerpt, MaxExcerptLength, nameof(excerpt));
        return source;
    }

    private static QuestionSource Create(QuestionSourceKind kind, Guid itemId, string title)
    {
        if (itemId == Guid.Empty)
        {
            throw new ArgumentException("Item ID cannot be empty.", nameof(itemId));
        }

        return new QuestionSource
        {
            Kind = kind,
            ItemId = itemId,
            Title = Cut(title, MaxTitleLength, nameof(title))
        };
    }

    /// <summary>Trims and cuts, never between the two halves of a character pair such as an emoji.</summary>
    private static string Cut(string value, int maxLength, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, name);

        var trimmed = value.Trim();
        if (trimmed.Length <= maxLength)
        {
            return trimmed;
        }

        var length = char.IsHighSurrogate(trimmed[maxLength - 1]) ? maxLength - 1 : maxLength;
        return trimmed[..length];
    }
}

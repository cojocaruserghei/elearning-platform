namespace EducationPlatform.Domain.Entities;

/// <summary>
/// One text in a question's conversation, by the student or by the teacher at that time (029 data-model.md
/// "CourseQuestionMessage"). Only <see cref="CourseQuestion"/> creates it.
/// </summary>
public sealed class CourseQuestionMessage
{
    private CourseQuestionMessage()
    {
    }

    public Guid Id { get; private set; }

    public Guid QuestionId { get; private set; }

    public Guid AuthorId { get; private set; }

    /// <summary>True when the teacher wrote it.</summary>
    public bool IsReply { get; private set; }

    public string Text { get; private set; } = string.Empty;

    public DateTimeOffset SentAt { get; private set; }

    /// <summary>The last correction; replies only.</summary>
    public DateTimeOffset? EditedAt { get; private set; }

    internal static CourseQuestionMessage Create(
        Guid questionId,
        Guid authorId,
        bool isReply,
        string text,
        DateTimeOffset sentAt)
    {
        if (authorId == Guid.Empty)
        {
            throw new ArgumentException("Author ID cannot be empty.", nameof(authorId));
        }

        return new CourseQuestionMessage
        {
            Id = Guid.CreateVersion7(sentAt),
            QuestionId = questionId,
            AuthorId = authorId,
            IsReply = isReply,
            Text = Normalize(text, isReply),
            SentAt = sentAt
        };
    }

    /// <summary>Replaces a reply's text (FR-014). The same text changes nothing.</summary>
    public void Correct(string text, DateTimeOffset at)
    {
        if (!IsReply)
        {
            throw new InvalidOperationException("Only a reply can be corrected.");
        }

        var normalized = Normalize(text, isReply: true);
        if (normalized == Text)
        {
            return;
        }

        Text = normalized;
        EditedAt = at;
    }

    private static string Normalize(string text, bool isReply)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);

        var trimmed = text.Trim();
        var maxLength = isReply ? CourseQuestion.MaxReplyLength : CourseQuestion.MaxStudentMessageLength;
        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException($"The text cannot exceed {maxLength} characters.", nameof(text));
        }

        return trimmed;
    }
}

using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Domain.Entities;

/// <summary>
/// The private conversation between one student and the course's teacher (029 data-model.md "CourseQuestion").
/// Its messages are a separate entity: each method that writes one returns it, and the handler adds it
/// through the repository (research R1).
/// </summary>
public sealed class CourseQuestion
{
    public const int MaxStudentMessageLength = 2000;
    public const int MaxReplyLength = 4000;

    /// <summary>Student messages without a reply in between (FR-007).</summary>
    public const int MaxStudentMessagesInRow = 20;

    /// <summary>Waiting questions of one student in one course (FR-007).</summary>
    public const int MaxWaitingPerStudent = 20;

    private CourseQuestion()
    {
    }

    public Guid Id { get; private set; }

    public Guid CourseId { get; private set; }

    public Guid StudentId { get; private set; }

    public QuestionStatus Status { get; private set; }

    /// <summary>Set when asked, never changed.</summary>
    public QuestionSource? Source { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset LastMessageAt { get; private set; }

    /// <summary>The newest message, to tell whether someone has seen it before resolving (research R6).</summary>
    public Guid LastMessageId { get; private set; }

    /// <summary>When the student started waiting; set exactly while Waiting.</summary>
    public DateTimeOffset? WaitingSince { get; private set; }

    public int MessageCount { get; private set; }

    public int StudentMessagesInRow { get; private set; }

    /// <summary>True after the first reply; then the question can't be deleted (BR-002).</summary>
    public bool HasReply { get; private set; }

    public static (CourseQuestion Question, CourseQuestionMessage Message) Ask(
        Guid courseId,
        Guid studentId,
        string text,
        QuestionSource? source,
        DateTimeOffset at)
    {
        if (courseId == Guid.Empty)
        {
            throw new ArgumentException("Course ID cannot be empty.", nameof(courseId));
        }

        if (studentId == Guid.Empty)
        {
            throw new ArgumentException("Student ID cannot be empty.", nameof(studentId));
        }

        var askedAt = ToStoredPrecision(at);
        var question = new CourseQuestion
        {
            Id = Guid.CreateVersion7(askedAt),
            CourseId = courseId,
            StudentId = studentId,
            Source = source,
            CreatedAt = askedAt
        };

        return (question, question.AddStudentMessage(text, askedAt));
    }

    public CourseQuestionMessage AddFollowUp(string text, DateTimeOffset at)
    {
        if (StudentMessagesInRow >= MaxStudentMessagesInRow)
        {
            throw new InvalidOperationException("Too many student messages without a reply in between.");
        }

        return AddStudentMessage(text, NextTime(at));
    }

    public CourseQuestionMessage AddReply(Guid teacherId, string text, DateTimeOffset at)
    {
        var message = CourseQuestionMessage.Create(Id, teacherId, isReply: true, text, NextTime(at));

        Record(message);
        Status = QuestionStatus.Answered;
        WaitingSince = null;
        StudentMessagesInRow = 0;
        HasReply = true;
        return message;
    }

    public void Resolve()
    {
        Status = QuestionStatus.Resolved;
        WaitingSince = null;
    }

    public void EnsureCanBeDeleted()
    {
        if (HasReply)
        {
            throw new InvalidOperationException("A question with a reply cannot be deleted.");
        }
    }

    private CourseQuestionMessage AddStudentMessage(string text, DateTimeOffset at)
    {
        var message = CourseQuestionMessage.Create(Id, StudentId, isReply: false, text, at);

        Record(message);
        Status = QuestionStatus.Waiting;
        WaitingSince ??= message.SentAt;
        StudentMessagesInRow++;
        return message;
    }

    private void Record(CourseQuestionMessage message)
    {
        LastMessageAt = message.SentAt;
        LastMessageId = message.Id;
        MessageCount++;
    }

    /// <summary>
    /// Always later than the last message, also when another server's clock is behind (research R11), so the
    /// order of the messages never depends on their IDs.
    /// </summary>
    private DateTimeOffset NextTime(DateTimeOffset at)
    {
        var time = ToStoredPrecision(at);
        return time > LastMessageAt ? time : LastMessageAt.AddMicroseconds(1);
    }

    /// <summary>PostgreSQL keeps microseconds; without this two different times could be stored as one.</summary>
    private static DateTimeOffset ToStoredPrecision(DateTimeOffset at) =>
        at.AddTicks(-(at.Ticks % TimeSpan.TicksPerMicrosecond));
}

using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.UnitTests.Domain.Entities;

/// <summary>029 data-model.md "CourseQuestion" and "QuestionStatus".</summary>
public sealed class CourseQuestionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 13, 10, 0, 0, TimeSpan.Zero);
    private readonly Guid courseId = Guid.NewGuid();
    private readonly Guid studentId = Guid.NewGuid();
    private readonly Guid teacherId = Guid.NewGuid();

    [Fact]
    public void Ask_StartsWaitingWithTheFirstMessage()
    {
        var source = QuestionSource.ForFaq(Guid.NewGuid(), "Where?");

        var (question, message) = CourseQuestion.Ask(courseId, studentId, "  Why?  ", source, Now);

        Assert.Equal(courseId, question.CourseId);
        Assert.Equal(studentId, question.StudentId);
        Assert.Equal(QuestionStatus.Waiting, question.Status);
        Assert.Same(source, question.Source);
        Assert.Equal(Now, question.CreatedAt);
        Assert.Equal(Now, question.LastMessageAt);
        Assert.Equal(Now, question.WaitingSince);
        Assert.Equal(message.Id, question.LastMessageId);
        Assert.Equal(1, question.MessageCount);
        Assert.Equal(1, question.StudentMessagesInRow);
        Assert.False(question.HasReply);

        Assert.Equal(question.Id, message.QuestionId);
        Assert.Equal(studentId, message.AuthorId);
        Assert.False(message.IsReply);
        Assert.Equal("Why?", message.Text);
    }

    [Fact]
    public void Ask_BadInput_Throws()
    {
        Assert.Throws<ArgumentException>(() => CourseQuestion.Ask(Guid.Empty, studentId, "Q", null, Now));
        Assert.Throws<ArgumentException>(() => CourseQuestion.Ask(courseId, Guid.Empty, "Q", null, Now));
        Assert.Throws<ArgumentException>(() => CourseQuestion.Ask(courseId, studentId, "  ", null, Now));
        Assert.Throws<ArgumentException>(() => Question().AddReply(Guid.Empty, "A", Now));
    }

    [Fact]
    public void Waiting_FollowUp_KeepsWaitingSince()
    {
        var question = Question();

        var message = question.AddFollowUp("And?", Now.AddMinutes(5));

        AssertState(question, QuestionStatus.Waiting, waitingSince: Now, message);
        Assert.Equal(2, question.StudentMessagesInRow);
    }

    [Fact]
    public void Waiting_Reply_Answers()
    {
        var question = Question();

        var message = question.AddReply(teacherId, "Because.", Now.AddMinutes(5));

        AssertState(question, QuestionStatus.Answered, waitingSince: null, message);
        Assert.True(message.IsReply);
        Assert.Equal(teacherId, message.AuthorId);
        Assert.Equal(0, question.StudentMessagesInRow);
        Assert.True(question.HasReply);
    }

    [Fact]
    public void Answered_FollowUp_WaitsFromThen()
    {
        var question = Answered();

        var message = question.AddFollowUp("And?", Now.AddHours(1));

        AssertState(question, QuestionStatus.Waiting, waitingSince: Now.AddHours(1), message);
        Assert.True(question.HasReply);
    }

    [Fact]
    public void Answered_Reply_StaysAnswered()
    {
        var question = Answered();

        AssertState(question, QuestionStatus.Answered, null, question.AddReply(teacherId, "Also.", Now.AddHours(1)), 3);
    }

    [Fact]
    public void Resolve_FromEveryState_StopsWaiting()
    {
        var waiting = Question();
        var answered = Answered();

        waiting.Resolve();
        answered.Resolve();
        answered.Resolve();

        Assert.Equal(QuestionStatus.Resolved, waiting.Status);
        Assert.Null(waiting.WaitingSince);
        Assert.Equal(QuestionStatus.Resolved, answered.Status);
        Assert.Equal(2, answered.MessageCount);
    }

    [Fact]
    public void Resolved_NewMessage_OpensItAgain()
    {
        var byStudent = Answered();
        byStudent.Resolve();
        byStudent.AddFollowUp("One more", Now.AddHours(2));
        Assert.Equal(QuestionStatus.Waiting, byStudent.Status);
        Assert.Equal(Now.AddHours(2), byStudent.WaitingSince);

        var byTeacher = Question();
        byTeacher.Resolve();
        byTeacher.AddReply(teacherId, "Also", Now.AddHours(2));
        Assert.Equal(QuestionStatus.Answered, byTeacher.Status);
    }

    [Fact]
    public void FollowUp_AfterTwentyInARow_Throws_AlsoWhenResolved_UntilAReply()
    {
        var question = Question();
        for (var i = 2; i <= CourseQuestion.MaxStudentMessagesInRow; i++)
        {
            question.AddFollowUp($"Message {i}", Now.AddMinutes(i));
        }

        Assert.Equal(20, question.StudentMessagesInRow);
        Assert.Throws<InvalidOperationException>(() => question.AddFollowUp("21", Now.AddHours(1)));

        question.Resolve();
        Assert.Throws<InvalidOperationException>(() => question.AddFollowUp("21", Now.AddHours(1)));

        question.AddReply(teacherId, "Enough", Now.AddHours(2));
        question.AddFollowUp("Thanks", Now.AddHours(3));
        Assert.Equal(1, question.StudentMessagesInRow);
    }

    [Fact]
    public void MessageTimes_AlwaysGrow_AlsoWhenAClockIsBehind()
    {
        var question = Question();

        var sameMoment = question.AddReply(teacherId, "A", Now);
        var behind = question.AddFollowUp("B", Now.AddMinutes(-1));

        Assert.True(sameMoment.SentAt > Now);
        Assert.True(behind.SentAt > sameMoment.SentAt);
        Assert.Equal(behind.SentAt, question.LastMessageAt);
    }

    [Fact]
    public void MessageTimes_HaveTheStoredPrecision()
    {
        // 3 ticks is less than PostgreSQL's microsecond: stored as given, both would get the same time.
        var question = CourseQuestion.Ask(courseId, studentId, "Q", null, Now.AddTicks(3)).Question;
        var reply = question.AddReply(teacherId, "A", Now.AddTicks(7));

        Assert.Equal(Now, question.CreatedAt);
        Assert.Equal(Now.AddMicroseconds(1), reply.SentAt);
    }

    [Fact]
    public void EnsureCanBeDeleted_ThrowsOnlyWithAReply()
    {
        var question = Question();
        question.Resolve();
        question.EnsureCanBeDeleted();

        Assert.Throws<InvalidOperationException>(() => Answered().EnsureCanBeDeleted());
    }

    private CourseQuestion Question() => CourseQuestion.Ask(courseId, studentId, "Why?", null, Now).Question;

    private CourseQuestion Answered()
    {
        var question = Question();
        question.AddReply(teacherId, "Because.", Now.AddMinutes(5));
        return question;
    }

    private static void AssertState(
        CourseQuestion question,
        QuestionStatus status,
        DateTimeOffset? waitingSince,
        CourseQuestionMessage last,
        int? messageCount = null)
    {
        Assert.Equal(status, question.Status);
        Assert.Equal(waitingSince, question.WaitingSince);
        Assert.Equal(last.Id, question.LastMessageId);
        Assert.Equal(last.SentAt, question.LastMessageAt);
        if (messageCount is not null)
        {
            Assert.Equal(messageCount, question.MessageCount);
        }
    }
}

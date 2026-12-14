using EducationPlatform.Domain.Entities;

namespace EducationPlatform.UnitTests.Domain.Entities;

/// <summary>029 data-model.md "CourseQuestionMessage".</summary>
public sealed class CourseQuestionMessageTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 13, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void StudentText_IsAtMost2000CharactersAfterTrimming()
    {
        Assert.Equal(2000, Ask(" " + new string('a', 2000) + " ").Message.Text.Length);
        Assert.Throws<ArgumentException>(() => Ask(new string('a', 2001)));
    }

    [Fact]
    public void ReplyText_IsAtMost4000CharactersAfterTrimming()
    {
        var question = Ask("Q").Question;

        Assert.Equal(4000, question.AddReply(Guid.NewGuid(), new string('a', 4000) + "\n", Now).Text.Length);
        Assert.Throws<ArgumentException>(() => question.AddReply(Guid.NewGuid(), new string('a', 4001), Now));
    }

    [Fact]
    public void LineBreaksInside_AreKept()
    {
        Assert.Equal("one\n\ntwo", Ask("one\n\ntwo\n").Message.Text);
    }

    [Fact]
    public void Correct_ReplacesTheTextAndMarksIt()
    {
        var reply = Ask("Q").Question.AddReply(Guid.NewGuid(), "Wrnog", Now);

        reply.Correct(" Wrong ", Now.AddHours(1));

        Assert.Equal("Wrong", reply.Text);
        Assert.Equal(Now.AddHours(1), reply.EditedAt);
    }

    [Fact]
    public void Correct_SameText_ChangesNothing()
    {
        var reply = Ask("Q").Question.AddReply(Guid.NewGuid(), "Right", Now);

        reply.Correct("Right  ", Now.AddHours(1));

        Assert.Null(reply.EditedAt);
    }

    [Fact]
    public void Correct_BadInput_Throws()
    {
        var (question, message) = Ask("Q");
        var reply = question.AddReply(Guid.NewGuid(), "A", Now);

        Assert.Throws<InvalidOperationException>(() => message.Correct("New", Now));
        Assert.Throws<ArgumentException>(() => reply.Correct(" ", Now));
        Assert.Throws<ArgumentException>(() => reply.Correct(new string('a', 4001), Now));
    }

    private static (CourseQuestion Question, CourseQuestionMessage Message) Ask(string text) =>
        CourseQuestion.Ask(Guid.NewGuid(), Guid.NewGuid(), text, null, Now);
}

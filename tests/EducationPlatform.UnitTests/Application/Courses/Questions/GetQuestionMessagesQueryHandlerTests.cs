using EducationPlatform.Application.Courses.Questions.UseCases.Queries.GetQuestionMessages;

namespace EducationPlatform.UnitTests.Application.Courses.Questions;

/// <summary>029 FR-011, FR-024.</summary>
public sealed class GetQuestionMessagesQueryHandlerTests
{
    private readonly QuestionTestKit kit = new();

    [Fact]
    public async Task BothSides_SeeTheMessagesOldestFirst_WithNamesAndTheirOwnMarked()
    {
        var question = kit.Seed(text: "Why?");
        await kit.AsTeacher().ReplyAsync(question.Id, "Because.");

        var student = (await kit.AsStudent().ReadAsync(question.Id)).Conversation!;
        var teacher = (await kit.AsTeacher().ReadAsync(question.Id)).Conversation!;

        Assert.Equal(["Why?", "Because."], student.Messages.Select(m => m.Message.Text));
        Assert.Equal(["Ana Popescu", "Ion Rusu"], student.Messages.Select(m => m.AuthorName));
        Assert.Equal([true, false], student.Messages.Select(m => m.IsMine));
        Assert.Equal([false, true], teacher.Messages.Select(m => m.IsMine));
        Assert.False(student.HasEarlier);
        Assert.Null(student.Question.Student);
        Assert.Equal("Ana Popescu", teacher.Question.Student!.DisplayName);
    }

    [Fact]
    public async Task MissingName_IsNull()
    {
        kit.Names.Remove(kit.StudentId);

        var result = await kit.AsTeacher().ReadAsync(kit.Seed().Id);

        Assert.Null(Assert.Single(result.Conversation!.Messages).AuthorName);
    }

    [Fact]
    public async Task LongConversation_IsReadInPartsFromTheEnd()
    {
        var question = kit.Seed(text: "0");
        for (var i = 1; i <= 60; i++)
        {
            kit.Repository.Messages.Add(question.AddReply(kit.TeacherId, i.ToString(), QuestionTestKit.Now.AddMinutes(i)));
        }

        var newest = (await kit.AsStudent().ReadAsync(question.Id)).Conversation!;
        Assert.Equal((50, "11", "60", true), (
            newest.Messages.Count,
            newest.Messages[0].Message.Text,
            newest.Messages[^1].Message.Text,
            newest.HasEarlier));

        var earlier = (await kit.AsStudent().ReadAsync(question.Id, newest.Messages[0].Message.Id)).Conversation!;
        Assert.Equal((11, "0", "10", false), (
            earlier.Messages.Count,
            earlier.Messages[0].Message.Text,
            earlier.Messages[^1].Message.Text,
            earlier.HasEarlier));
    }

    [Fact]
    public async Task BeforeOfAnotherQuestion_IsRefused()
    {
        var question = kit.Seed();
        var other = kit.Seed();

        var result = await kit.AsStudent().ReadAsync(question.Id, other.LastMessageId);

        Assert.Equal(GetQuestionMessagesError.InvalidBefore, result.Error);
    }

    [Fact]
    public async Task AnotherStudentsQuestion_IsNotFound_AlsoWithABadBefore()
    {
        var question = kit.Seed(Guid.NewGuid());

        Assert.Equal(GetQuestionMessagesError.NotFound, (await kit.AsStudent().ReadAsync(question.Id)).Error);
        Assert.Equal(
            GetQuestionMessagesError.NotFound,
            (await kit.AsStudent().ReadAsync(question.Id, Guid.NewGuid())).Error);
    }
}

using EducationPlatform.Application.Courses.Questions.UseCases.Commands.SendReply;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.UnitTests.Application.Courses.Questions;

/// <summary>029 US1, FR-008, FR-010, BR-003.</summary>
public sealed class SendReplyCommandHandlerTests
{
    private readonly QuestionTestKit kit = new();

    [Fact]
    public async Task Teacher_Replies()
    {
        var question = kit.Seed(text: "Why?");

        var result = await kit.AsTeacher().ReplyAsync(question.Id, " Because. ");

        Assert.True(result.Succeeded);
        Assert.Equal(QuestionStatus.Answered, question.Status);
        Assert.Equal("Why?", result.Question!.Text);
        Assert.Equal("Ana Popescu", result.Question.Student!.DisplayName);
        Assert.Equal("Because.", result.Message!.Message.Text);
        Assert.Equal(kit.TeacherId, result.Message.Message.AuthorId);
        Assert.Equal("Ion Rusu", result.Message.AuthorName);
        Assert.True(result.Message.IsMine);
        Assert.Equal(1, kit.UnitOfWork.Saves);
        Assert.Equal(("Replied", question.Id, null), Assert.Single(kit.Notifier.Calls));
    }

    [Fact]
    public async Task UnpublishedCourse_StillAllowsReplies()
    {
        var question = kit.Seed();
        kit.Course.Unpublish(QuestionTestKit.Now);

        Assert.True((await kit.AsTeacher().ReplyAsync(question.Id)).Succeeded);
    }

    [Fact]
    public async Task ArchivedCourse_IsRefused()
    {
        var question = kit.Seed();
        kit.Course.Archive(QuestionTestKit.Now);

        await AssertRefusedAsync(kit.AsTeacher(), question, SendReplyError.CourseArchived);
    }

    [Fact]
    public async Task StudentWhoLeft_IsRefused()
    {
        var question = kit.Seed();
        kit.Withdraw(kit.StudentId);

        await AssertRefusedAsync(kit.AsTeacher(), question, SendReplyError.StudentNotEnrolled);
    }

    [Fact]
    public async Task Student_IsNotFound()
    {
        await AssertRefusedAsync(kit.AsStudent(), kit.Seed(), SendReplyError.NotFound);
    }

    [Fact]
    public async Task QuestionOfAnotherCourseOrDeleted_IsNotFound()
    {
        var (other, message) = CourseQuestion.Ask(Guid.NewGuid(), kit.StudentId, "Q", null, QuestionTestKit.Now);
        kit.Repository.Questions.Add(other);
        kit.Repository.Messages.Add(message);

        await AssertRefusedAsync(kit.AsTeacher(), other, SendReplyError.NotFound);
        Assert.Equal(SendReplyError.NotFound, (await kit.AsTeacher().ReplyAsync(Guid.NewGuid())).Error);
    }

    private async Task AssertRefusedAsync(
        QuestionTestKit.Caller caller,
        CourseQuestion question,
        SendReplyError expected)
    {
        Assert.Equal(expected, (await caller.ReplyAsync(question.Id)).Error);
        Assert.Equal(1, question.MessageCount);
        Assert.Empty(kit.Notifier.Calls);
        Assert.Equal(0, kit.UnitOfWork.Saves);
    }
}

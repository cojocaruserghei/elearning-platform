using EducationPlatform.Application.Courses.Questions.UseCases.Commands.CorrectReply;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.UnitTests.Application.Courses.Questions;

/// <summary>029 US6, FR-014.</summary>
public sealed class CorrectReplyCommandHandlerTests
{
    private readonly QuestionTestKit kit = new();
    private readonly CourseQuestion question;
    private readonly CourseQuestionMessage reply;

    public CorrectReplyCommandHandlerTests()
    {
        question = kit.Seed();
        reply = question.AddReply(kit.TeacherId, "Becuase.", QuestionTestKit.Now.AddMinutes(-30));
        kit.Repository.Messages.Add(reply);
    }

    [Theory]
    [InlineData(QuestionStatus.Answered)]
    [InlineData(QuestionStatus.Waiting)]
    [InlineData(QuestionStatus.Resolved)]
    public async Task OwnReply_GetsTheNewText_AndNothingElseChanges(QuestionStatus status)
    {
        if (status == QuestionStatus.Waiting)
        {
            question.AddFollowUp("And?", QuestionTestKit.Now.AddMinutes(-20));
        }
        else if (status == QuestionStatus.Resolved)
        {
            question.Resolve();
        }

        var before = (question.LastMessageId, question.LastMessageAt, question.MessageCount);

        var result = await kit.AsTeacher().CorrectAsync(question.Id, reply.Id, " Because. ");

        Assert.True(result.Succeeded);
        Assert.Equal("Because.", result.Message!.Message.Text);
        Assert.Equal(QuestionTestKit.Now, result.Message.Message.EditedAt);
        Assert.Equal(("Ion Rusu", true), (result.Message.AuthorName, result.Message.IsMine));
        Assert.Equal(status, question.Status);
        Assert.Equal(before, (question.LastMessageId, question.LastMessageAt, question.MessageCount));
        Assert.Empty(kit.Notifier.Calls);
    }

    [Fact]
    public async Task ReplyOfTheFormerTeacher_IsNotYours()
    {
        var newTeacher = Guid.NewGuid();
        kit.Course.ReassignTeacher(newTeacher, QuestionTestKit.Now);

        await AssertRefusedAsync(kit.As(newTeacher, "Teacher"), CorrectReplyError.NotYourReply);
        await AssertRefusedAsync(kit.AsTeacher(), CorrectReplyError.NotFound);
    }

    [Fact]
    public async Task StudentsMessageOrOneOfAnotherQuestion_IsNotFound()
    {
        var other = kit.Seed();
        var asked = kit.Repository.Messages.Single(message => message.QuestionId == question.Id && !message.IsReply);

        Assert.Equal(CorrectReplyError.NotFound, (await kit.AsTeacher().CorrectAsync(question.Id, asked.Id)).Error);
        Assert.Equal(CorrectReplyError.NotFound, (await kit.AsTeacher().CorrectAsync(other.Id, reply.Id)).Error);
        Assert.Equal(0, kit.UnitOfWork.Saves);
    }

    [Fact]
    public async Task Student_IsNotFound()
    {
        await AssertRefusedAsync(kit.AsStudent(), CorrectReplyError.NotFound);
    }

    [Fact]
    public async Task ArchivedCourse_IsRefused()
    {
        kit.Course.Archive(QuestionTestKit.Now);

        await AssertRefusedAsync(kit.AsTeacher(), CorrectReplyError.CourseArchived);
    }

    [Fact]
    public async Task StudentWhoLeft_IsRefused()
    {
        kit.Withdraw(kit.StudentId);

        await AssertRefusedAsync(kit.AsTeacher(), CorrectReplyError.StudentNotEnrolled);
    }

    private async Task AssertRefusedAsync(QuestionTestKit.Caller caller, CorrectReplyError expected)
    {
        Assert.Equal(expected, (await caller.CorrectAsync(question.Id, reply.Id)).Error);
        Assert.Equal(("Becuase.", null), (reply.Text, reply.EditedAt));
        Assert.Equal(0, kit.UnitOfWork.Saves);
    }
}

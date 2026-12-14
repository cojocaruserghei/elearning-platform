using EducationPlatform.Application.Courses.Questions.UseCases.Commands.SendFollowUp;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.UnitTests.Application.Courses.Questions;

/// <summary>029 US4, FR-007, FR-010, FR-012.</summary>
public sealed class SendFollowUpCommandHandlerTests
{
    private readonly QuestionTestKit kit = new();

    [Theory]
    [InlineData(QuestionStatus.Waiting)]
    [InlineData(QuestionStatus.Answered)]
    [InlineData(QuestionStatus.Resolved)]
    public async Task StudentWhoAsked_WritesAgain_AndTheQuestionWaits(QuestionStatus before)
    {
        var question = kit.Seed(text: "Why?");
        if (before != QuestionStatus.Waiting)
        {
            question.AddReply(kit.TeacherId, "Because.", QuestionTestKit.Now.AddMinutes(-30));
        }

        if (before == QuestionStatus.Resolved)
        {
            question.Resolve();
        }

        var result = await kit.AsStudent().FollowUpAsync(question.Id, " And then? ");

        Assert.True(result.Succeeded);
        Assert.Equal(QuestionStatus.Waiting, question.Status);
        Assert.Equal("Why?", result.Question!.Text);
        Assert.Null(result.Question.Student);
        Assert.Equal("And then?", result.Message!.Message.Text);
        Assert.False(result.Message.Message.IsReply);
        Assert.Equal("Ana Popescu", result.Message.AuthorName);
        Assert.True(result.Message.IsMine);
        Assert.Equal(1, kit.UnitOfWork.Saves);
        Assert.Equal(("FollowUp", question.Id, "Ana Popescu"), Assert.Single(kit.Notifier.Calls));
    }

    [Fact]
    public async Task TeacherAndOtherStudents_AreNotFound()
    {
        var question = kit.Seed();
        var other = Guid.NewGuid();
        kit.Enroll(other);

        await AssertRefusedAsync(kit.AsTeacher(), question, SendFollowUpError.NotFound);
        await AssertRefusedAsync(kit.As(other, "Student"), question, SendFollowUpError.NotFound);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task UnpublishedOrArchivedCourse_IsRefused(bool archived)
    {
        var question = kit.Seed();
        kit.Course.Unpublish(QuestionTestKit.Now);
        if (archived)
        {
            kit.Course.Archive(QuestionTestKit.Now);
        }

        await AssertRefusedAsync(kit.AsStudent(), question, SendFollowUpError.CourseNotPublished);
    }

    [Fact]
    public async Task TwentyInARow_RefusesTheNext_UntilAReply()
    {
        var question = kit.Seed();
        for (var i = 1; i < CourseQuestion.MaxStudentMessagesInRow; i++)
        {
            Assert.True((await kit.AsStudent().FollowUpAsync(question.Id)).Succeeded);
        }

        Assert.Equal(SendFollowUpError.TooManyInRow, (await kit.AsStudent().FollowUpAsync(question.Id)).Error);
        Assert.Equal(20, question.MessageCount);

        Assert.True((await kit.AsTeacher().ReplyAsync(question.Id)).Succeeded);
        Assert.True((await kit.AsStudent().FollowUpAsync(question.Id)).Succeeded);
    }

    [Fact]
    public async Task TwentyWaitingQuestions_DoNotStopAFollowUp()
    {
        var question = kit.Seed();
        question.Resolve();
        for (var i = 0; i < CourseQuestion.MaxWaitingPerStudent; i++)
        {
            kit.Seed();
        }

        Assert.True((await kit.AsStudent().FollowUpAsync(question.Id)).Succeeded);
    }

    private async Task AssertRefusedAsync(
        QuestionTestKit.Caller caller,
        CourseQuestion question,
        SendFollowUpError expected)
    {
        Assert.Equal(expected, (await caller.FollowUpAsync(question.Id)).Error);
        Assert.Equal(1, question.MessageCount);
        Assert.Empty(kit.Notifier.Calls);
        Assert.Equal(0, kit.UnitOfWork.Saves);
    }
}

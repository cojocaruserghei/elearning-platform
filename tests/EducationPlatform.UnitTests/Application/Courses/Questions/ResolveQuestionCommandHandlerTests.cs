using EducationPlatform.Application.Courses.Questions.UseCases.Commands.ResolveQuestion;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.UnitTests.Application.Courses.Questions;

/// <summary>029 US4, FR-013, research R6.</summary>
public sealed class ResolveQuestionCommandHandlerTests
{
    private readonly QuestionTestKit kit = new();

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task EitherSide_Resolves_AlsoInAnUnpublishedCourse(bool asTeacher)
    {
        var question = kit.Seed();
        kit.Course.Unpublish(QuestionTestKit.Now);

        var result = await (asTeacher ? kit.AsTeacher() : kit.AsStudent()).ResolveAsync(question.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(QuestionStatus.Resolved, question.Status);
        Assert.Equal(asTeacher ? "Ana Popescu" : null, result.Question!.Student?.DisplayName);
        Assert.Equal(1, kit.UnitOfWork.Saves);
        Assert.Empty(kit.Notifier.Calls);
    }

    [Fact]
    public async Task AlreadyResolved_SucceedsAndChangesNothing_AlsoWithAnOlderMessage()
    {
        var question = kit.Seed();
        var seen = question.LastMessageId;
        question.AddReply(kit.TeacherId, "Because.", QuestionTestKit.Now);
        question.Resolve();

        Assert.True((await kit.AsStudent().ResolveAsync(question.Id, seen)).Succeeded);
        Assert.Equal(QuestionStatus.Resolved, question.Status);
        Assert.Equal(0, kit.UnitOfWork.Saves);
    }

    [Fact]
    public async Task MessageTheCallerHasNotSeen_IsRefused()
    {
        var question = kit.Seed();
        var seen = question.LastMessageId;
        question.AddFollowUp("And?", QuestionTestKit.Now);

        await AssertRefusedAsync(kit.AsTeacher(), question, ResolveQuestionError.NewMessage, seen);
    }

    [Fact]
    public async Task ArchivedCourse_IsRefused()
    {
        var question = kit.Seed();
        kit.Course.Archive(QuestionTestKit.Now);

        await AssertRefusedAsync(kit.AsStudent(), question, ResolveQuestionError.CourseArchived);
        await AssertRefusedAsync(kit.AsTeacher(), question, ResolveQuestionError.CourseArchived);
    }

    [Fact]
    public async Task StudentWhoLeft_IsRefusedForTheTeacher_AndNotFoundForThemself()
    {
        var question = kit.Seed();
        kit.Withdraw(kit.StudentId);

        await AssertRefusedAsync(kit.AsTeacher(), question, ResolveQuestionError.StudentNotEnrolled);
        await AssertRefusedAsync(kit.AsStudent(), question, ResolveQuestionError.NotFound);
    }

    private async Task AssertRefusedAsync(
        QuestionTestKit.Caller caller,
        CourseQuestion question,
        ResolveQuestionError expected,
        Guid? lastMessageId = null)
    {
        Assert.Equal(expected, (await caller.ResolveAsync(question.Id, lastMessageId)).Error);
        Assert.Equal(QuestionStatus.Waiting, question.Status);
        Assert.Equal(0, kit.UnitOfWork.Saves);
    }
}

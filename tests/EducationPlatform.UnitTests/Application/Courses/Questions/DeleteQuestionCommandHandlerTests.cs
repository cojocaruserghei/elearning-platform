using EducationPlatform.Application.Courses.Questions.UseCases.Commands.DeleteQuestion;
using EducationPlatform.Domain.Entities;

namespace EducationPlatform.UnitTests.Application.Courses.Questions;

/// <summary>029 US6, FR-025, BR-002, BR-003.</summary>
public sealed class DeleteQuestionCommandHandlerTests
{
    private readonly QuestionTestKit kit = new();

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WithoutAReply_IsRemoved_AlsoWhenResolved_AndNobodyIsTold(bool resolved)
    {
        var question = kit.Seed();
        if (resolved)
        {
            question.Resolve();
        }

        Assert.True((await kit.AsStudent().DeleteAsync(question.Id)).Succeeded);

        Assert.Empty(kit.Repository.Questions);
        Assert.Equal(1, kit.UnitOfWork.Saves);
        Assert.Empty(kit.Notifier.Calls);
    }

    [Fact]
    public async Task UnpublishedCourse_StillAllowsIt()
    {
        var question = kit.Seed();
        kit.Course.Unpublish(QuestionTestKit.Now);

        Assert.True((await kit.AsStudent().DeleteAsync(question.Id)).Succeeded);
    }

    [Fact]
    public async Task WithAReply_IsRefused_AlsoAfterAFollowUp()
    {
        var question = kit.Seed();
        question.AddReply(kit.TeacherId, "Because.", QuestionTestKit.Now);
        question.AddFollowUp("And?", QuestionTestKit.Now);

        await AssertRefusedAsync(kit.AsStudent(), question, DeleteQuestionError.HasReply);
    }

    [Fact]
    public async Task ArchivedCourse_IsRefused()
    {
        var question = kit.Seed();
        kit.Course.Archive(QuestionTestKit.Now);

        await AssertRefusedAsync(kit.AsStudent(), question, DeleteQuestionError.CourseArchived);
    }

    [Fact]
    public async Task TeacherAndOtherStudents_AreNotFound()
    {
        var question = kit.Seed();
        var other = Guid.NewGuid();
        kit.Enroll(other);

        await AssertRefusedAsync(kit.AsTeacher(), question, DeleteQuestionError.NotFound);
        await AssertRefusedAsync(kit.As(other, "Student"), question, DeleteQuestionError.NotFound);
    }

    private async Task AssertRefusedAsync(
        QuestionTestKit.Caller caller,
        CourseQuestion question,
        DeleteQuestionError expected)
    {
        Assert.Equal(expected, (await caller.DeleteAsync(question.Id)).Error);
        Assert.Same(question, Assert.Single(kit.Repository.Questions));
        Assert.Equal(0, kit.UnitOfWork.Saves);
    }
}

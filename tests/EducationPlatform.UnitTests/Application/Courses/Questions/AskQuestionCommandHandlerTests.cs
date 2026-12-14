using EducationPlatform.Application.Courses.Questions.Models;
using EducationPlatform.Application.Courses.Questions.UseCases.Commands.AskQuestion;
using EducationPlatform.Application.Recordings.Models;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.Courses.Questions;

/// <summary>029 US1, FR-001, FR-007.</summary>
public sealed class AskQuestionCommandHandlerTests
{
    private readonly QuestionTestKit kit = new();

    [Fact]
    public async Task EnrolledStudent_Asks()
    {
        var result = await kit.AsStudent().AskAsync("  Why?  ");

        Assert.True(result.Succeeded);
        var question = Assert.Single(kit.Repository.Questions);
        Assert.Same(question, result.Question!.Question);
        Assert.Equal("Why?", result.Question.Text);
        Assert.Null(result.Question.Student);
        Assert.Equal(kit.StudentId, question.StudentId);
        Assert.Equal(QuestionStatus.Waiting, question.Status);
        Assert.Equal(QuestionTestKit.Now, question.CreatedAt);
        Assert.Equal(question.Id, Assert.Single(kit.Repository.Messages).QuestionId);
        Assert.True(kit.Repository.StudentLocked);
        Assert.Equal(1, kit.UnitOfWork.Saves);
        Assert.Equal(("Asked", question.Id, "Ana Popescu"), Assert.Single(kit.Notifier.Calls));
    }

    [Fact]
    public async Task Source_IsSavedWithTheQuestion_OrRefusesIt()
    {
        var id = Guid.NewGuid();
        var recording = SessionRecording.Start(
            Guid.NewGuid(), id, "recordings/r/", "EG_1", QuestionTestKit.Now.AddDays(-1));
        recording.Complete("recordings/r/index.m3u8", 600, 1000, QuestionTestKit.Now);
        kit.Recordings
            .Setup(x => x.GetContextAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RecordingContext(recording, kit.Course.Id, recording.CourseSessionId, "Week 3"));

        await AssertRefusedAsync(
            kit.AsStudent(),
            AskQuestionError.InvalidSourceTime,
            new QuestionSourceChoice(QuestionSourceKind.Recording, id, 601));
        await AssertRefusedAsync(
            kit.AsStudent(),
            AskQuestionError.InvalidSource,
            new QuestionSourceChoice(QuestionSourceKind.Recording, Guid.NewGuid()));

        var result = await kit.AsStudent().AskAsync(
            source: new QuestionSourceChoice(QuestionSourceKind.Recording, id, 90));

        Assert.True(result.Question!.SourceAvailable);
        Assert.Equal(("Week 3", 90), (
            result.Question.Question.Source!.Title,
            result.Question.Question.Source.TimeSeconds));
    }

    [Fact]
    public async Task PublishedCourse_WithoutAnEnrollment_IsNotEnrolled()
    {
        kit.Withdraw(kit.StudentId);

        await AssertRefusedAsync(kit.AsStudent(), AskQuestionError.NotEnrolled);
        await AssertRefusedAsync(kit.AsTeacher(), AskQuestionError.NotEnrolled);
        await AssertRefusedAsync(kit.As(Guid.NewGuid(), "Admin"), AskQuestionError.NotEnrolled);
    }

    [Fact]
    public async Task HiddenCourse_WithoutAnEnrollment_IsNotFound()
    {
        kit.Course.Unpublish(QuestionTestKit.Now);

        await AssertRefusedAsync(kit.As(Guid.NewGuid(), "Student"), AskQuestionError.NotFound);
        await AssertRefusedAsync(kit.AsTeacher(), AskQuestionError.NotFound);
    }

    [Fact]
    public async Task MissingCourseOrNotSignedIn_IsNotFound()
    {
        Assert.Equal(AskQuestionError.NotFound, (await kit.AsStudent().AskAsync(courseId: Guid.NewGuid())).Error);
        await AssertRefusedAsync(kit.As(null), AskQuestionError.NotFound);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task EnrolledInAnUnpublishedOrArchivedCourse_IsRefused(bool archived)
    {
        kit.Course.Unpublish(QuestionTestKit.Now);
        if (archived)
        {
            kit.Course.Archive(QuestionTestKit.Now);
        }

        await AssertRefusedAsync(kit.AsStudent(), AskQuestionError.CourseNotPublished);
    }

    [Fact]
    public async Task TwentyWaiting_RefusesTheNext_UntilOneStopsWaiting()
    {
        for (var i = 0; i < CourseQuestion.MaxWaitingPerStudent; i++)
        {
            kit.Seed();
        }

        var refused = await kit.AsStudent().AskAsync();
        Assert.Equal(AskQuestionError.TooManyWaiting, refused.Error);
        Assert.Equal(20, kit.Repository.Questions.Count);
        Assert.Empty(kit.Notifier.Calls);
        Assert.Equal(0, kit.UnitOfWork.Saves);

        kit.Repository.Questions[0].Resolve();
        Assert.True((await kit.AsStudent().AskAsync()).Succeeded);
    }

    [Fact]
    public async Task AnotherStudentsWaitingQuestions_DoNotCount()
    {
        var other = Guid.NewGuid();
        for (var i = 0; i < CourseQuestion.MaxWaitingPerStudent; i++)
        {
            kit.Seed(other);
        }

        Assert.True((await kit.AsStudent().AskAsync()).Succeeded);
    }

    private async Task AssertRefusedAsync(
        QuestionTestKit.Caller caller,
        AskQuestionError expected,
        QuestionSourceChoice? source = null)
    {
        Assert.Equal(expected, (await caller.AskAsync(source: source)).Error);
        Assert.Empty(kit.Repository.Questions);
        Assert.Empty(kit.Notifier.Calls);
        Assert.Equal(0, kit.UnitOfWork.Saves);
    }
}

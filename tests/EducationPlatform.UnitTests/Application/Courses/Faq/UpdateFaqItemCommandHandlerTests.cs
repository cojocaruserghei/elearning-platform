using EducationPlatform.Application.Courses.Faq.UseCases.Commands.UpdateFaqItem;
using EducationPlatform.UnitTests.Application.Courses.Materials;
using Moq;

namespace EducationPlatform.UnitTests.Application.Courses.Faq;

/// <summary>Spec 012 US4.</summary>
public sealed class UpdateFaqItemCommandHandlerTests
{
    [Fact]
    public async Task Success_UpdatesAndNotifies()
    {
        var kit = new FaqTestKit(new ContentTestKit("Teacher"));
        var item = kit.Add(0);

        var result = await Handle(kit, item.Id, "New?", "New.");

        Assert.True(result.Succeeded);
        Assert.Equal("New?", item.Question);
        Assert.Equal("New.", item.Answer);
        Assert.Equal(ContentTestKit.Now, item.UpdatedAt);
        kit.Notifier.Verify(x => x.FaqUpdatedAsync(kit.Content.Course, item, It.IsAny<CancellationToken>()), Times.Once);
        kit.Content.VerifySaved();
    }

    [Fact]
    public async Task EntryInAnotherCourseOrMissing_GetsNotFound()
    {
        var kit = new FaqTestKit(new ContentTestKit("Teacher"));

        var result = await Handle(kit, Guid.NewGuid());

        Assert.Equal(UpdateFaqItemError.NotFound, result.Error);
        kit.VerifyNotNotified();
        kit.Content.VerifyNotSaved();
    }

    [Theory]
    [InlineData("Teacher", false, false, UpdateFaqItemError.NotFound)]
    [InlineData("Student", true, false, UpdateFaqItemError.Forbidden)]
    [InlineData("Teacher", true, true, UpdateFaqItemError.CourseArchived)]
    public async Task NoChangeAccess_IsRefused(string role, bool owner, bool archived, UpdateFaqItemError expected)
    {
        var content = new ContentTestKit(role, owner, archived);
        if (role == "Student")
        {
            content.Enrolled();
        }

        var kit = new FaqTestKit(content);
        var item = kit.Add(0);

        var result = await Handle(kit, item.Id);

        Assert.Equal(expected, result.Error);
        Assert.Equal("Q?", item.Question);
        kit.VerifyNotNotified();
    }

    private static Task<UpdateFaqItemResult> Handle(FaqTestKit kit, Guid itemId, string question = "Q?", string answer = "A.") =>
        new UpdateFaqItemCommandHandler(
                kit.Content.Access,
                kit.Faq.Object,
                kit.Notifier.Object,
                kit.Content.UnitOfWork.Object,
                kit.Content.Time)
            .Handle(new UpdateFaqItemCommand(kit.Content.Course.Id, itemId, question, answer), CancellationToken.None);
}

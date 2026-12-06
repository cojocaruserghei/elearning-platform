using EducationPlatform.Application.Courses.Faq;
using EducationPlatform.Application.Courses.Faq.UseCases.Commands.AddFaqItem;
using EducationPlatform.Domain.Entities;
using EducationPlatform.UnitTests.Application.Courses.Materials;
using Moq;

namespace EducationPlatform.UnitTests.Application.Courses.Faq;

/// <summary>Spec 012 US4, research R11.</summary>
public sealed class AddFaqItemCommandHandlerTests
{
    [Fact]
    public async Task Success_GoesToTheEnd_AndNotifiesStudents()
    {
        var kit = new FaqTestKit(new ContentTestKit("Teacher"));
        kit.Add(0);
        kit.Add(4);

        var result = await Handle(kit, "  Where are the slides?  ", "Under **Materials**.");

        Assert.True(result.Succeeded);
        var item = result.Item!;
        Assert.Equal(5, item.SortOrder);
        Assert.Equal("Where are the slides?", item.Question);
        Assert.Equal(kit.Content.Course.Id, item.CourseId);
        Assert.Equal(ContentTestKit.Now, item.CreatedAt);
        kit.Faq.Verify(x => x.AddAsync(item, It.IsAny<CancellationToken>()), Times.Once);
        kit.Notifier.Verify(x => x.FaqUpdatedAsync(kit.Content.Course, item, It.IsAny<CancellationToken>()), Times.Once);
        kit.Content.VerifySaved();
    }

    [Fact]
    public async Task FirstEntry_GetsZero()
    {
        var kit = new FaqTestKit(new ContentTestKit("Admin"));

        Assert.Equal(0, (await Handle(kit)).Item!.SortOrder);
    }

    [Fact]
    public async Task AtTheLimit_IsRefused()
    {
        var kit = new FaqTestKit(new ContentTestKit("Teacher"));
        for (var i = 0; i < FaqLimits.MaxItemsPerCourse; i++)
        {
            kit.Add(i);
        }

        var result = await Handle(kit);

        Assert.Equal(AddFaqItemError.FaqLimitReached, result.Error);
        kit.Faq.Verify(x => x.AddAsync(It.IsAny<CourseFaqItem>(), It.IsAny<CancellationToken>()), Times.Never);
        kit.VerifyNotNotified();
        kit.Content.VerifyNotSaved();
    }

    [Fact]
    public async Task OneBelowTheLimit_IsAllowed()
    {
        var kit = new FaqTestKit(new ContentTestKit("Teacher"));
        for (var i = 0; i < FaqLimits.MaxItemsPerCourse - 1; i++)
        {
            kit.Add(i);
        }

        Assert.True((await Handle(kit)).Succeeded);
        Assert.Equal(100, FaqLimits.MaxItemsPerCourse);
    }

    [Theory]
    [InlineData("Teacher", false, false, AddFaqItemError.NotFound)]
    [InlineData("Student", true, false, AddFaqItemError.Forbidden)]
    [InlineData("Teacher", true, true, AddFaqItemError.CourseArchived)]
    public async Task NoChangeAccess_IsRefused(string role, bool owner, bool archived, AddFaqItemError expected)
    {
        var content = new ContentTestKit(role, owner, archived);
        if (role == "Student")
        {
            content.Enrolled();
        }

        var kit = new FaqTestKit(content);

        var result = await Handle(kit);

        Assert.Equal(expected, result.Error);
        kit.VerifyNotNotified();
        kit.Content.VerifyNotSaved();
    }

    private static Task<AddFaqItemResult> Handle(FaqTestKit kit, string question = "Q?", string answer = "A.") =>
        new AddFaqItemCommandHandler(
                kit.Content.Access,
                kit.Faq.Object,
                kit.Notifier.Object,
                kit.Content.UnitOfWork.Object,
                kit.Content.Time)
            .Handle(new AddFaqItemCommand(kit.Content.Course.Id, question, answer), CancellationToken.None);
}

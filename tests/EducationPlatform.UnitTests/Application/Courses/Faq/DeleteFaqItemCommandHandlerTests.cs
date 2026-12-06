using EducationPlatform.Application.Courses.Faq.UseCases.Commands.DeleteFaqItem;
using EducationPlatform.Domain.Entities;
using EducationPlatform.UnitTests.Application.Courses.Materials;
using Moq;

namespace EducationPlatform.UnitTests.Application.Courses.Faq;

/// <summary>Spec 012 US4: delete notifies no one.</summary>
public sealed class DeleteFaqItemCommandHandlerTests
{
    [Fact]
    public async Task Success_Removes()
    {
        var kit = new FaqTestKit(new ContentTestKit("Admin"));
        var item = kit.Add(0);

        var result = await Handle(kit, item.Id);

        Assert.True(result.Succeeded);
        kit.Faq.Verify(x => x.Remove(item), Times.Once);
        kit.Content.VerifySaved();
    }

    [Fact]
    public async Task Missing_GetsNotFound()
    {
        var kit = new FaqTestKit(new ContentTestKit("Teacher"));

        Assert.Equal(DeleteFaqItemError.NotFound, (await Handle(kit, Guid.NewGuid())).Error);
        kit.Content.VerifyNotSaved();
    }

    [Theory]
    [InlineData("Teacher", false, false, DeleteFaqItemError.NotFound)]
    [InlineData("Student", true, false, DeleteFaqItemError.Forbidden)]
    [InlineData("Teacher", true, true, DeleteFaqItemError.CourseArchived)]
    public async Task NoChangeAccess_IsRefused(string role, bool owner, bool archived, DeleteFaqItemError expected)
    {
        var content = new ContentTestKit(role, owner, archived);
        if (role == "Student")
        {
            content.Enrolled();
        }

        var kit = new FaqTestKit(content);
        var item = kit.Add(0);

        Assert.Equal(expected, (await Handle(kit, item.Id)).Error);
        kit.Faq.Verify(x => x.Remove(It.IsAny<CourseFaqItem>()), Times.Never);
    }

    private static Task<DeleteFaqItemResult> Handle(FaqTestKit kit, Guid itemId) =>
        new DeleteFaqItemCommandHandler(kit.Content.Access, kit.Faq.Object, kit.Content.UnitOfWork.Object)
            .Handle(new DeleteFaqItemCommand(kit.Content.Course.Id, itemId), CancellationToken.None);
}

using EducationPlatform.Application.Courses.Faq.UseCases.Commands.ReorderFaqItems;
using EducationPlatform.UnitTests.Application.Courses.Materials;

namespace EducationPlatform.UnitTests.Application.Courses.Faq;

/// <summary>Spec 012 US4, research R11.</summary>
public sealed class ReorderFaqItemsCommandHandlerTests
{
    [Fact]
    public async Task Success_RewritesZeroOneTwo_WithoutNotifying()
    {
        var kit = new FaqTestKit(new ContentTestKit("Teacher"));
        var a = kit.Add(0);
        var b = kit.Add(3);
        var c = kit.Add(7);

        var result = await Handle(kit, [c.Id, a.Id, b.Id]);

        Assert.True(result.Succeeded);
        Assert.Equal(0, c.SortOrder);
        Assert.Equal(1, a.SortOrder);
        Assert.Equal(2, b.SortOrder);
        kit.VerifyNotNotified();
        kit.Content.VerifySaved();
    }

    [Fact]
    public async Task EmptyCourse_EmptyList_Succeeds()
    {
        var kit = new FaqTestKit(new ContentTestKit("Teacher"));

        Assert.True((await Handle(kit, [])).Succeeded);
    }

    public static TheoryData<string> Mismatches => ["missing", "extra", "repeated", "foreign"];

    [Theory]
    [MemberData(nameof(Mismatches))]
    public async Task NotExactlyTheCourseEntries_GetsOrderMismatch(string kind)
    {
        var kit = new FaqTestKit(new ContentTestKit("Teacher"));
        var a = kit.Add(0);
        var b = kit.Add(1);

        Guid[] ids = kind switch
        {
            "missing" => [a.Id],
            "extra" => [a.Id, b.Id, Guid.NewGuid()],
            "repeated" => [a.Id, a.Id],
            _ => [a.Id, Guid.NewGuid()]
        };

        var result = await Handle(kit, ids);

        Assert.Equal(ReorderFaqItemsError.OrderMismatch, result.Error);
        Assert.Equal(0, a.SortOrder);
        Assert.Equal(1, b.SortOrder);
        kit.Content.VerifyNotSaved();
    }

    [Theory]
    [InlineData("Teacher", false, false, ReorderFaqItemsError.NotFound)]
    [InlineData("Student", true, false, ReorderFaqItemsError.Forbidden)]
    [InlineData("Teacher", true, true, ReorderFaqItemsError.CourseArchived)]
    public async Task NoChangeAccess_IsRefused(string role, bool owner, bool archived, ReorderFaqItemsError expected)
    {
        var content = new ContentTestKit(role, owner, archived);
        if (role == "Student")
        {
            content.Enrolled();
        }

        var kit = new FaqTestKit(content);
        var a = kit.Add(0);

        Assert.Equal(expected, (await Handle(kit, [a.Id])).Error);
        kit.Content.VerifyNotSaved();
    }

    private static Task<ReorderFaqItemsResult> Handle(FaqTestKit kit, Guid[] ids) =>
        new ReorderFaqItemsCommandHandler(
                kit.Content.Access,
                kit.Faq.Object,
                kit.Content.UnitOfWork.Object,
                kit.Content.Time)
            .Handle(new ReorderFaqItemsCommand(kit.Content.Course.Id, ids), CancellationToken.None);
}

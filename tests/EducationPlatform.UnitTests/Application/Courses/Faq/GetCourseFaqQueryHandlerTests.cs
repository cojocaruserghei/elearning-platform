using EducationPlatform.Application.Courses.Faq.UseCases.Queries.GetCourseFaq;
using EducationPlatform.Domain.Enums;
using EducationPlatform.UnitTests.Application.Courses.Materials;

namespace EducationPlatform.UnitTests.Application.Courses.Faq;

/// <summary>Spec 012 US4.</summary>
public sealed class GetCourseFaqQueryHandlerTests
{
    [Fact]
    public async Task ActiveStudent_GetsTheOrderedList()
    {
        var kit = new FaqTestKit(new ContentTestKit("Student").Enrolled());
        var second = kit.Add(1, "Second?");
        var first = kit.Add(0, "First?");

        var result = await Handle(kit);

        Assert.True(result.Succeeded);
        Assert.Equal([first.Id, second.Id], result.Items.Select(i => i.Id));
    }

    [Fact]
    public async Task ArchivedCourse_IsStillReadable()
    {
        var kit = new FaqTestKit(new ContentTestKit("Teacher", archived: true));

        Assert.True((await Handle(kit)).Succeeded);
    }

    [Fact]
    public async Task WithdrawnStudent_GetsNotFound()
    {
        var kit = new FaqTestKit(new ContentTestKit("Student").Enrolled(EnrollmentStatus.Withdrawn));

        Assert.Equal(GetCourseFaqError.NotFound, (await Handle(kit)).Error);
    }

    [Fact]
    public async Task OtherTeacher_GetsNotFound()
    {
        var kit = new FaqTestKit(new ContentTestKit("Teacher", owner: false));

        Assert.Equal(GetCourseFaqError.NotFound, (await Handle(kit)).Error);
    }

    private static Task<GetCourseFaqResult> Handle(FaqTestKit kit) =>
        new GetCourseFaqQueryHandler(kit.Content.Access, kit.Faq.Object)
            .Handle(new GetCourseFaqQuery(kit.Content.Course.Id), CancellationToken.None);
}

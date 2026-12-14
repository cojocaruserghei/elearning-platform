using EducationPlatform.Application.Courses.Questions.UseCases.Queries.GetCourseQuestions;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.UnitTests.Application.Courses.Questions;

/// <summary>029 FR-021 to FR-023.</summary>
public sealed class GetCourseQuestionsQueryHandlerTests
{
    private readonly QuestionTestKit kit = new();

    [Fact]
    public async Task Student_SeesOnlyTheirOwn_WithoutTheWaitingNumber()
    {
        var own = kit.Seed();
        kit.Seed(Guid.NewGuid());

        var result = await kit.AsStudent().ListAsync();

        Assert.Equal(own.Id, Assert.Single(result.Items).Question.Id);
        Assert.Null(result.Items[0].Student);
        Assert.Equal(1, result.TotalCount);
        Assert.Null(result.WaitingCount);
    }

    [Fact]
    public async Task Teacher_SeesAll_WithNamesAndTheWaitingNumber()
    {
        kit.Seed();
        var gone = Guid.NewGuid();
        kit.Seed(gone);

        var result = await kit.AsTeacher().ListAsync();

        Assert.Equal(2, result.TotalCount);
        Assert.Equal(1, result.WaitingCount);
        var enrolled = result.Items.Single(item => item.Question.StudentId == kit.StudentId).Student!;
        Assert.Equal(("Ana Popescu", true), (enrolled.DisplayName, enrolled.IsEnrolled));
        var left = result.Items.Single(item => item.Question.StudentId == gone).Student!;
        Assert.Equal((null, false), (left.DisplayName, left.IsEnrolled));
    }

    [Fact]
    public async Task Filter_IsPassedOn()
    {
        kit.Seed();
        var resolved = kit.Seed();
        resolved.Resolve();

        var result = await kit.AsTeacher().ListAsync(QuestionStatus.Resolved);

        Assert.Equal(resolved.Id, Assert.Single(result.Items).Question.Id);
        Assert.Equal(1, result.WaitingCount);
    }

    [Fact]
    public async Task NoAccess_IsNotFound()
    {
        kit.Seed();

        var result = await kit.As(Guid.NewGuid(), "Admin").ListAsync();

        Assert.Equal(GetCourseQuestionsError.NotFound, result.Error);
        Assert.Empty(result.Items);
        Assert.Null(result.WaitingCount);
    }

    [Theory]
    [InlineData(1, 20, true)]
    [InlineData(1, 50, true)]
    [InlineData(0, 20, false)]
    [InlineData(1, 0, false)]
    [InlineData(1, 51, false)]
    public void Validator_ChecksThePage(int pageNumber, int pageSize, bool valid)
    {
        var query = new GetCourseQuestionsQuery(Guid.NewGuid(), null, pageNumber, pageSize);

        Assert.Equal(valid, new GetCourseQuestionsQueryValidator().Validate(query).IsValid);
    }
}

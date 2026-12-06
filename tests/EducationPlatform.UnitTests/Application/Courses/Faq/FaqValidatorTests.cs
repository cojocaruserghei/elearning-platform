using EducationPlatform.Application.Courses.Faq.UseCases.Commands.AddFaqItem;
using EducationPlatform.Application.Courses.Faq.UseCases.Commands.ReorderFaqItems;
using EducationPlatform.Application.Courses.Faq.UseCases.Commands.UpdateFaqItem;
using EducationPlatform.Domain.Entities;

namespace EducationPlatform.UnitTests.Application.Courses.Faq;

/// <summary>data-model.md <c>CourseFaqItem.Question</c> and <c>CourseFaqItem.Answer</c>.</summary>
public sealed class FaqValidatorTests
{
    private static readonly Guid CourseId = Guid.NewGuid();

    [Fact]
    public void Add_Valid_Passes() =>
        Assert.True(new AddFaqItemCommandValidator().Validate(new AddFaqItemCommand(CourseId, "Q?", "A.")).IsValid);

    [Theory]
    [InlineData("", "A.", "Question")]
    [InlineData("   ", "A.", "Question")]
    [InlineData("Q?", "", "Answer")]
    [InlineData("Q?", "  ", "Answer")]
    public void Add_EmptyText_Fails(string question, string answer, string property)
    {
        var result = new AddFaqItemCommandValidator().Validate(new AddFaqItemCommand(CourseId, question, answer));

        Assert.Contains(result.Errors, e => e.PropertyName == property);
    }

    [Fact]
    public void Add_LengthsAreCountedAfterTrimming()
    {
        var validator = new AddFaqItemCommandValidator();
        var atLimit = new AddFaqItemCommand(
            CourseId,
            "  " + new string('q', CourseFaqItem.MaxQuestionLength) + "  ",
            new string('a', CourseFaqItem.MaxAnswerLength));
        var tooLong = new AddFaqItemCommand(
            CourseId,
            new string('q', CourseFaqItem.MaxQuestionLength + 1),
            new string('a', CourseFaqItem.MaxAnswerLength + 1));

        Assert.True(validator.Validate(atLimit).IsValid);
        var errors = validator.Validate(tooLong).Errors.Select(e => e.PropertyName).ToList();
        Assert.Contains("Question", errors);
        Assert.Contains("Answer", errors);
    }

    [Fact]
    public void Update_UsesTheSameRules()
    {
        var validator = new UpdateFaqItemCommandValidator();

        Assert.True(validator.Validate(new UpdateFaqItemCommand(CourseId, Guid.NewGuid(), "Q?", "A.")).IsValid);
        Assert.False(validator.Validate(new UpdateFaqItemCommand(CourseId, Guid.NewGuid(), "", "A.")).IsValid);
        Assert.False(validator.Validate(new UpdateFaqItemCommand(CourseId, Guid.Empty, "Q?", "A.")).IsValid);
    }

    [Fact]
    public void Reorder_EmptyId_Fails()
    {
        var validator = new ReorderFaqItemsCommandValidator();

        Assert.True(validator.Validate(new ReorderFaqItemsCommand(CourseId, [Guid.NewGuid()])).IsValid);
        Assert.True(validator.Validate(new ReorderFaqItemsCommand(CourseId, [])).IsValid);
        Assert.False(validator.Validate(new ReorderFaqItemsCommand(CourseId, [Guid.Empty])).IsValid);
    }
}

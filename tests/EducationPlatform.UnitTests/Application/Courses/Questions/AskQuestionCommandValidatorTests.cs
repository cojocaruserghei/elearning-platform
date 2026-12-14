using EducationPlatform.Application.Courses.Questions.Models;
using EducationPlatform.Application.Courses.Questions.UseCases.Commands.AskQuestion;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.UnitTests.Application.Courses.Questions;

/// <summary>029 FR-002.</summary>
public sealed class AskQuestionCommandValidatorTests
{
    private readonly AskQuestionCommandValidator validator = new();

    [Theory]
    [InlineData(1, true)]
    [InlineData(2000, true)]
    [InlineData(2001, false)]
    [InlineData(0, false)]
    public void Text_Has1To2000CharactersAfterTrimming(int length, bool valid)
    {
        var text = $"  {new string('a', length)}\n";

        Assert.Equal(valid, validator.Validate(new AskQuestionCommand(Guid.NewGuid(), text)).IsValid);
    }

    [Fact]
    public void Error_NamesTheFieldAndNeverQuotesTheText()
    {
        var text = "MARKER" + new string('a', 2001);

        var error = Assert.Single(validator.Validate(new AskQuestionCommand(Guid.NewGuid(), text)).Errors);

        Assert.Equal("Text", error.PropertyName);
        Assert.DoesNotContain("MARKER", error.ErrorMessage);
    }

    [Theory]
    [InlineData(QuestionSourceKind.Recording, null, true)]
    [InlineData(QuestionSourceKind.Recording, 0, true)]
    [InlineData(QuestionSourceKind.Recording, -1, false)]
    [InlineData(QuestionSourceKind.Document, null, true)]
    [InlineData(QuestionSourceKind.Document, 5, false)]
    [InlineData(QuestionSourceKind.Faq, 5, false)]
    [InlineData(QuestionSourceKind.ChatMessage, 5, false)]
    [InlineData((QuestionSourceKind)9, null, false)]
    public void Source_NeedsAKnownKind_AndATimeOnlyForARecording(QuestionSourceKind kind, int? time, bool valid)
    {
        var source = new QuestionSourceChoice(kind, Guid.NewGuid(), time);

        Assert.Equal(valid, validator.Validate(new AskQuestionCommand(Guid.NewGuid(), "Why?", source)).IsValid);
    }

    [Fact]
    public void Source_WithoutAnItem_IsInvalid()
    {
        var source = new QuestionSourceChoice(QuestionSourceKind.Faq, Guid.Empty);

        Assert.False(validator.Validate(new AskQuestionCommand(Guid.NewGuid(), "Why?", source)).IsValid);
    }

    [Fact]
    public void EmptyCourse_IsInvalid()
    {
        Assert.False(validator.Validate(new AskQuestionCommand(Guid.Empty, "Why?")).IsValid);
    }
}

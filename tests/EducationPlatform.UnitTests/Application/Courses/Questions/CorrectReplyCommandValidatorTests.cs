using EducationPlatform.Application.Courses.Questions.UseCases.Commands.CorrectReply;

namespace EducationPlatform.UnitTests.Application.Courses.Questions;

/// <summary>029 FR-008, FR-014.</summary>
public sealed class CorrectReplyCommandValidatorTests
{
    private static readonly CorrectReplyCommand Valid =
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Because.");

    private readonly CorrectReplyCommandValidator validator = new();

    [Theory]
    [InlineData(1, true)]
    [InlineData(4000, true)]
    [InlineData(4001, false)]
    [InlineData(0, false)]
    public void Text_Has1To4000CharactersAfterTrimming(int length, bool valid)
    {
        Assert.Equal(valid, validator.Validate(Valid with { Text = $" {new string('a', length)} " }).IsValid);
    }

    [Fact]
    public void EmptyIds_AreInvalid()
    {
        Assert.False(validator.Validate(Valid with { CourseId = Guid.Empty }).IsValid);
        Assert.False(validator.Validate(Valid with { QuestionId = Guid.Empty }).IsValid);
        Assert.False(validator.Validate(Valid with { MessageId = Guid.Empty }).IsValid);
    }
}

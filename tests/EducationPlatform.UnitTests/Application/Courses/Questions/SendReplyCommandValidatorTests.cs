using EducationPlatform.Application.Courses.Questions.UseCases.Commands.SendReply;

namespace EducationPlatform.UnitTests.Application.Courses.Questions;

/// <summary>029 FR-008.</summary>
public sealed class SendReplyCommandValidatorTests
{
    private readonly SendReplyCommandValidator validator = new();

    [Theory]
    [InlineData(1, true)]
    [InlineData(4000, true)]
    [InlineData(4001, false)]
    [InlineData(0, false)]
    public void Text_Has1To4000CharactersAfterTrimming(int length, bool valid)
    {
        var command = new SendReplyCommand(Guid.NewGuid(), Guid.NewGuid(), $" {new string('a', length)} ");

        Assert.Equal(valid, validator.Validate(command).IsValid);
    }

    [Fact]
    public void EmptyIds_AreInvalid()
    {
        Assert.False(validator.Validate(new SendReplyCommand(Guid.Empty, Guid.NewGuid(), "A")).IsValid);
        Assert.False(validator.Validate(new SendReplyCommand(Guid.NewGuid(), Guid.Empty, "A")).IsValid);
    }
}

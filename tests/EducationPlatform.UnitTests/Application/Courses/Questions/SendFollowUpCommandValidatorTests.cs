using EducationPlatform.Application.Courses.Questions.UseCases.Commands.SendFollowUp;

namespace EducationPlatform.UnitTests.Application.Courses.Questions;

/// <summary>029 FR-002.</summary>
public sealed class SendFollowUpCommandValidatorTests
{
    private readonly SendFollowUpCommandValidator validator = new();

    [Theory]
    [InlineData(1, true)]
    [InlineData(2000, true)]
    [InlineData(2001, false)]
    [InlineData(0, false)]
    public void Text_Has1To2000CharactersAfterTrimming(int length, bool valid)
    {
        var command = new SendFollowUpCommand(Guid.NewGuid(), Guid.NewGuid(), $" {new string('a', length)} ");

        Assert.Equal(valid, validator.Validate(command).IsValid);
    }

    [Fact]
    public void EmptyIds_AreInvalid()
    {
        Assert.False(validator.Validate(new SendFollowUpCommand(Guid.Empty, Guid.NewGuid(), "A")).IsValid);
        Assert.False(validator.Validate(new SendFollowUpCommand(Guid.NewGuid(), Guid.Empty, "A")).IsValid);
    }
}

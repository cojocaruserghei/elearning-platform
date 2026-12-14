using EducationPlatform.Application.Courses.Questions.UseCases.Commands.ResolveQuestion;

namespace EducationPlatform.UnitTests.Application.Courses.Questions;

/// <summary>029 contracts/questions-api.md section 7.</summary>
public sealed class ResolveQuestionCommandValidatorTests
{
    private readonly ResolveQuestionCommandValidator validator = new();

    [Fact]
    public void EveryIdIsRequired()
    {
        var id = Guid.NewGuid();

        Assert.True(validator.Validate(new ResolveQuestionCommand(id, id, id)).IsValid);
        Assert.False(validator.Validate(new ResolveQuestionCommand(Guid.Empty, id, id)).IsValid);
        Assert.False(validator.Validate(new ResolveQuestionCommand(id, Guid.Empty, id)).IsValid);
        Assert.False(validator.Validate(new ResolveQuestionCommand(id, id, Guid.Empty)).IsValid);
    }
}

using EducationPlatform.Application.Courses.UseCases.Commands.UnpublishCourse;

namespace EducationPlatform.UnitTests.Application.Courses;

public sealed class UnpublishCourseCommandValidatorTests
{
    private readonly UnpublishCourseCommandValidator _validator = new();

    [Fact]
    public void Validate_WhenIdIsEmpty_ShouldFail()
    {
        var result = _validator.Validate(new UnpublishCourseCommand(Guid.Empty));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error =>
            error.PropertyName == nameof(UnpublishCourseCommand.Id));
    }

    [Fact]
    public void Validate_WhenIdIsSet_ShouldPass()
    {
        var result = _validator.Validate(new UnpublishCourseCommand(Guid.NewGuid()));

        Assert.True(result.IsValid);
    }
}

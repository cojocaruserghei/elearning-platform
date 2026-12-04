using EducationPlatform.Application.Courses.UseCases.Commands.ArchiveCourse;

namespace EducationPlatform.UnitTests.Application.Courses;

public sealed class ArchiveCourseCommandValidatorTests
{
    private readonly ArchiveCourseCommandValidator _validator = new();

    [Fact]
    public void Validate_WhenIdIsEmpty_ShouldFail()
    {
        var result = _validator.Validate(new ArchiveCourseCommand(Guid.Empty));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error =>
            error.PropertyName == nameof(ArchiveCourseCommand.Id));
    }

    [Fact]
    public void Validate_WhenIdIsSet_ShouldPass()
    {
        var result = _validator.Validate(new ArchiveCourseCommand(Guid.NewGuid()));

        Assert.True(result.IsValid);
    }
}

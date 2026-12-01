using EducationPlatform.Application.Courses.UseCases.Commands.CreateCourse;

namespace EducationPlatform.UnitTests.Application.Courses;

public sealed class CreateCourseCommandValidatorTests
{
    private readonly CreateCourseCommandValidator _validator = new();

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_WhenTitleIsEmpty_ShouldFail(string title)
    {
        var command = new CreateCourseCommand(title, null, null);

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error =>
            error.PropertyName == nameof(CreateCourseCommand.Title));
    }

    [Fact]
    public void Validate_WhenTitleExceedsMaximumLength_ShouldFail()
    {
        var command = new CreateCourseCommand(
            new string('A', 201),
            null,
            null);

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error =>
            error.PropertyName == nameof(CreateCourseCommand.Title));
    }

    [Fact]
    public void Validate_WhenDescriptionExceedsMaximumLength_ShouldFail()
    {
        var command = new CreateCourseCommand(
            "Valid title",
            new string('A', 4001),
            null);

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error =>
            error.PropertyName == nameof(CreateCourseCommand.Description));
    }

    [Fact]
    public void Validate_WhenCommandIsValid_ShouldPass()
    {
        var command = new CreateCourseCommand(
            "Introduction to C#",
            "Learn the fundamentals of C#.",
            null);

        var result = _validator.Validate(command);

        Assert.True(result.IsValid);
    }
}

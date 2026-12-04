using EducationPlatform.Application.Courses.UseCases.Commands.UpdateCourseDetails;

namespace EducationPlatform.UnitTests.Application.Courses;

public sealed class UpdateCourseDetailsCommandValidatorTests
{
    private readonly UpdateCourseDetailsCommandValidator _validator = new();

    [Fact]
    public void Validate_WhenIdIsEmpty_ShouldFail()
    {
        var command = new UpdateCourseDetailsCommand(
            Guid.Empty, "Valid title", null);

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error =>
            error.PropertyName == nameof(UpdateCourseDetailsCommand.Id));
    }

    [Fact]
    public void Validate_WhenTitleIsEmpty_ShouldFail()
    {
        var command = new UpdateCourseDetailsCommand(
            Guid.NewGuid(), "", null);

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error =>
            error.PropertyName == nameof(UpdateCourseDetailsCommand.Title));
    }

    [Fact]
    public void Validate_WhenTitleExceedsMaximumLength_ShouldFail()
    {
        var command = new UpdateCourseDetailsCommand(
            Guid.NewGuid(), new string('a', 201), null);

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error =>
            error.PropertyName == nameof(UpdateCourseDetailsCommand.Title));
    }

    [Fact]
    public void Validate_WhenDescriptionExceedsMaximumLength_ShouldFail()
    {
        var command = new UpdateCourseDetailsCommand(
            Guid.NewGuid(), "Valid title", new string('a', 4001));

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error =>
            error.PropertyName == nameof(UpdateCourseDetailsCommand.Description));
    }

    [Fact]
    public void Validate_WhenCommandIsValid_ShouldPass()
    {
        var command = new UpdateCourseDetailsCommand(
            Guid.NewGuid(),
            "C# Fundamentals - Updated",
            "Updated course description");

        var result = _validator.Validate(command);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_WhenDescriptionIsNull_ShouldPass()
    {
        var command = new UpdateCourseDetailsCommand(
            Guid.NewGuid(), "Updated title", null);

        var result = _validator.Validate(command);

        Assert.True(result.IsValid);
    }
}

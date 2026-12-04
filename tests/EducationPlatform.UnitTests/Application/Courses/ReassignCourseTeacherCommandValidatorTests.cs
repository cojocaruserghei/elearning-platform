using EducationPlatform.Application.Courses.UseCases.Commands.ReassignCourseTeacher;

namespace EducationPlatform.UnitTests.Application.Courses;

public sealed class ReassignCourseTeacherCommandValidatorTests
{
    private readonly ReassignCourseTeacherCommandValidator _validator = new();

    [Fact]
    public void Validate_WhenIdIsEmpty_ShouldFail()
    {
        var result = _validator.Validate(
            new ReassignCourseTeacherCommand(Guid.Empty, Guid.NewGuid()));

        Assert.Contains(result.Errors, error =>
            error.PropertyName == nameof(ReassignCourseTeacherCommand.Id));
    }

    [Fact]
    public void Validate_WhenTeacherIdIsEmpty_ShouldFail()
    {
        var result = _validator.Validate(
            new ReassignCourseTeacherCommand(Guid.NewGuid(), Guid.Empty));

        Assert.Contains(result.Errors, error =>
            error.PropertyName == nameof(ReassignCourseTeacherCommand.TeacherId));
    }

    [Fact]
    public void Validate_WhenBothAreSet_ShouldPass()
    {
        var result = _validator.Validate(
            new ReassignCourseTeacherCommand(Guid.NewGuid(), Guid.NewGuid()));

        Assert.True(result.IsValid);
    }
}

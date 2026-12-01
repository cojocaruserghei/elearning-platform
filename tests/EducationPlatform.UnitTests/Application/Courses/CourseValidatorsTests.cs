using EducationPlatform.Application.Courses.UseCases.Commands.CreateCourse;
using EducationPlatform.Application.Courses.UseCases.Queries.GetCourses;
using EducationPlatform.Application.Courses.UseCases.Commands.UpdateCourseDetails;

namespace EducationPlatform.UnitTests.Application.Courses;

public class CourseValidatorsTests
{
    private readonly CreateCourseCommandValidator _createCourseValidator = new();
    private readonly GetCoursesQueryValidator _getCoursesValidator = new();
    private readonly UpdateCourseDetailsCommandValidator _updateCourseDetailsValidator = new();

    [Fact]
    public void CreateCourse_WhenTitleIsEmpty_ShouldFailValidation()
    {
        var command = new CreateCourseCommand("", null, null);

        var result = _createCourseValidator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error => error.PropertyName == nameof(command.Title));
    }

    [Fact]
    public void CreateCourse_WhenTitleExceeds200Characters_ShouldFailValidation()
    {
        var command = new CreateCourseCommand(
            new string('a', 201), null, null);

        var result = _createCourseValidator.Validate(command);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void CreateCourse_WhenDescriptionExceeds4000Characters_ShouldFailValidation()
    {
        var command = new CreateCourseCommand(
            "Valid title", new string('a', 4001), null);

        var result = _createCourseValidator.Validate(command);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void CreateCourse_WhenInputIsValid_ShouldPassValidation()
    {
        var command = new CreateCourseCommand(
            "C# Fundamentals", "Introduction to C#", null);

        var result = _createCourseValidator.Validate(command);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void UpdateCourseDetails_WhenIdIsEmpty_ShouldFailValidation()
    {
        var command = new UpdateCourseDetailsCommand(
            Guid.Empty, "Valid title", null);

        var result = _updateCourseDetailsValidator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error => error.PropertyName == nameof(command.Id));
    }

    [Fact]
    public void UpdateCourseDetails_WhenTitleIsEmpty_ShouldFailValidation()
    {
        var command = new UpdateCourseDetailsCommand(
            Guid.NewGuid(), "", null);

        var result = _updateCourseDetailsValidator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error => error.PropertyName == nameof(command.Title));
    }

    [Fact]
    public void UpdateCourseDetails_WhenTitleExceeds200Characters_ShouldFailValidation()
    {
        var command = new UpdateCourseDetailsCommand(
            Guid.NewGuid(), new string('a', 201), null);

        var result = _updateCourseDetailsValidator.Validate(command);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void UpdateCourseDetails_WhenDescriptionExceeds4000Characters_ShouldFailValidation()
    {
        var command = new UpdateCourseDetailsCommand(
            Guid.NewGuid(), "Valid title", new string('a', 4001));

        var result = _updateCourseDetailsValidator.Validate(command);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void UpdateCourseDetails_WhenInputIsValid_ShouldPassValidation()
    {
        var command = new UpdateCourseDetailsCommand(
            Guid.NewGuid(),
            "C# Fundamentals - Updated",
            "Updated course description");

        var result = _updateCourseDetailsValidator.Validate(command);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void UpdateCourseDetails_WhenOptionalDescriptionIsNull_ShouldPassValidation()
    {
        var command = new UpdateCourseDetailsCommand(
            Guid.NewGuid(), "Updated title", null);

        var result = _updateCourseDetailsValidator.Validate(command);

        Assert.True(result.IsValid);
    }



    [Theory]
    [InlineData(0, 10)]
    [InlineData(-1, 10)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public void GetCourses_WhenPaginationIsInvalid_ShouldFailValidation(
        int pageNumber,
        int pageSize)
    {
        var query = new GetCoursesQuery(pageNumber, pageSize);

        var result = _getCoursesValidator.Validate(query);

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(1, 10)]
    [InlineData(2, 100)]
    public void GetCourses_WhenPaginationIsValid_ShouldPassValidation(
        int pageNumber,
        int pageSize)
    {
        var query = new GetCoursesQuery(pageNumber, pageSize);

        var result = _getCoursesValidator.Validate(query);

        Assert.True(result.IsValid);
    }
}

using EducationPlatform.Application.Courses.Models;
using EducationPlatform.Application.Courses.UseCases.Queries.GetCourses;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.UnitTests.Application.Courses;

public sealed class GetCoursesQueryValidatorTests
{
    private readonly GetCoursesQueryValidator _validator = new();

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_WhenPageNumberIsInvalid_ShouldFail(int pageNumber)
    {
        var query = new GetCoursesQuery(pageNumber, 10);

        var result = _validator.Validate(query);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error =>
            error.PropertyName == nameof(GetCoursesQuery.PageNumber));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void Validate_WhenPageSizeIsOutsideAllowedRange_ShouldFail(int pageSize)
    {
        var query = new GetCoursesQuery(1, pageSize);

        var result = _validator.Validate(query);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error =>
            error.PropertyName == nameof(GetCoursesQuery.PageSize));
    }

    [Fact]
    public void Validate_WhenSearchIsLongerThan200CharactersAfterTrimming_ShouldFail()
    {
        var query = new GetCoursesQuery(1, 10, new string('a', 201));

        var result = _validator.Validate(query);

        Assert.Contains(result.Errors, error =>
            error.PropertyName == nameof(GetCoursesQuery.Search));
    }

    [Fact]
    public void Validate_WhenSearchIs200CharactersWithSurroundingSpaces_ShouldPass()
    {
        var query = new GetCoursesQuery(1, 10, "  " + new string('a', 200) + "  ");

        Assert.True(_validator.Validate(query).IsValid);
    }

    [Fact]
    public void Validate_WhenStatusIsNotACourseStatus_ShouldFail()
    {
        var query = new GetCoursesQuery(1, 10, Status: (CourseStatus)99);

        var result = _validator.Validate(query);

        Assert.Contains(result.Errors, error =>
            error.PropertyName == nameof(GetCoursesQuery.Status));
    }

    [Fact]
    public void Validate_WhenSortIsNotACourseListSort_ShouldFail()
    {
        var query = new GetCoursesQuery(1, 10, Sort: (CourseListSort)99);

        var result = _validator.Validate(query);

        Assert.Contains(result.Errors, error =>
            error.PropertyName == nameof(GetCoursesQuery.Sort));
    }

    [Theory]
    [InlineData(CourseListSort.Newest)]
    [InlineData(CourseListSort.Oldest)]
    public void Validate_WhenSortIsDefined_ShouldPass(CourseListSort sort)
    {
        var result = _validator.Validate(new GetCoursesQuery(1, 10, Sort: sort));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_WhenTeacherIdIsEmpty_ShouldFail()
    {
        var query = new GetCoursesQuery(1, 10, TeacherId: Guid.Empty);

        var result = _validator.Validate(query);

        Assert.Contains(result.Errors, error =>
            error.PropertyName == nameof(GetCoursesQuery.TeacherId));
    }

    [Theory]
    [InlineData(null, null, false)]
    [InlineData("alg", CourseStatus.Draft, true)]
    [InlineData("", CourseStatus.Archived, false)]
    [InlineData("100% _sure", CourseStatus.Published, true)]
    public void Validate_WhenFiltersAreValid_ShouldPass(string? search, CourseStatus? status, bool withTeacher)
    {
        var query = new GetCoursesQuery(1, 10, search, status, withTeacher ? Guid.NewGuid() : null);

        Assert.True(_validator.Validate(query).IsValid);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(1, 10)]
    [InlineData(1, 100)]
    [InlineData(2, 100)]
    [InlineData(5, 20)]
    public void Validate_WhenPaginationIsValid_ShouldPass(
        int pageNumber,
        int pageSize)
    {
        var query = new GetCoursesQuery(pageNumber, pageSize);

        var result = _validator.Validate(query);

        Assert.True(result.IsValid);
    }
}

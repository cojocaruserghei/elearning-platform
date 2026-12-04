using EducationPlatform.Application.Courses.UseCases.Queries.GetCourses;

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

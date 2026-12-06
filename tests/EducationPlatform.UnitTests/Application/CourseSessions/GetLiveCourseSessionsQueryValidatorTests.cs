using EducationPlatform.Application.CourseSessions.UseCases.Queries.GetLiveCourseSessions;

namespace EducationPlatform.UnitTests.Application.CourseSessions;

public sealed class GetLiveCourseSessionsQueryValidatorTests
{
    private readonly GetLiveCourseSessionsQueryValidator validator = new();

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_PageBelowOne_Fails(int page)
    {
        var result = validator.Validate(new GetLiveCourseSessionsQuery(page, 20));

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(GetLiveCourseSessionsQuery.Page));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    public void Validate_PageSizeOutOfRange_Fails(int pageSize)
    {
        var result = validator.Validate(new GetLiveCourseSessionsQuery(1, pageSize));

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(GetLiveCourseSessionsQuery.PageSize));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(1, 20)]
    [InlineData(3, 50)]
    public void Validate_ValidPaging_Passes(int page, int pageSize)
    {
        Assert.True(validator.Validate(new GetLiveCourseSessionsQuery(page, pageSize)).IsValid);
    }

    [Fact]
    public void Defaults_AreFirstPageOfTwenty()
    {
        var query = new GetLiveCourseSessionsQuery();

        Assert.Equal(1, query.Page);
        Assert.Equal(20, query.PageSize);
    }
}

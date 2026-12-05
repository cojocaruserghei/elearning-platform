using EducationPlatform.Application.Identity.UseCases.Queries.SearchStudents;

namespace EducationPlatform.UnitTests.Application.Identity;

public sealed class SearchStudentsQueryValidatorTests
{
    private readonly SearchStudentsQueryValidator validator = new();

    [Theory]
    [InlineData("ana")]
    [InlineData("  ana  ")]
    [InlineData("ana@example.com")]
    public void Validate_AcceptsThreeOrMoreCharacters(string search)
    {
        Assert.True(validator.Validate(new SearchStudentsQuery(search, 1, 20)).IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ab")]
    [InlineData("  ab  ")]
    public void Validate_RejectsShortSearch(string search)
    {
        Assert.False(validator.Validate(new SearchStudentsQuery(search, 1, 20)).IsValid);
    }

    [Fact]
    public void Validate_RejectsLongSearch()
    {
        Assert.True(validator.Validate(new SearchStudentsQuery(new string('a', 256), 1, 20)).IsValid);
        Assert.False(validator.Validate(new SearchStudentsQuery(new string('a', 257), 1, 20)).IsValid);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 51)]
    public void Validate_RejectsBadPaging(int page, int pageSize)
    {
        Assert.False(validator.Validate(new SearchStudentsQuery("ana", page, pageSize)).IsValid);
    }

    [Fact]
    public void Validate_AcceptsPageSizeFifty()
    {
        Assert.True(validator.Validate(new SearchStudentsQuery("ana", 3, 50)).IsValid);
    }
}

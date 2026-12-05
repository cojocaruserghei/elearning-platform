using EducationPlatform.Application.Identity;
using EducationPlatform.Application.Identity.UseCases.Queries.ListTeachers;

namespace EducationPlatform.UnitTests.Application.Identity;

// 007 data-model.md ListTeachersQuery.
public sealed class ListTeachersQueryValidatorTests
{
    private readonly ListTeachersQueryValidator validator = new();

    [Theory]
    [InlineData(null, 1, 1)]
    [InlineData("", 1, 20)]
    [InlineData("maria", 3, IdentityRules.MaxPageSize)]
    public void Validate_ValidQuery_Passes(string? search, int page, int pageSize)
    {
        Assert.True(validator.Validate(new ListTeachersQuery(search, page, pageSize)).IsValid);
    }

    [Fact]
    public void Validate_SearchAtTheLimit_Passes()
    {
        var search = new string('a', IdentityRules.MaxSearchLength);

        Assert.True(validator.Validate(new ListTeachersQuery(search, 1, 20)).IsValid);
    }

    [Fact]
    public void Validate_SearchOverTheLimit_Fails()
    {
        var search = new string('a', IdentityRules.MaxSearchLength + 1);

        Assert.False(validator.Validate(new ListTeachersQuery(search, 1, 20)).IsValid);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(-1, 20)]
    [InlineData(1, 0)]
    [InlineData(1, IdentityRules.MaxPageSize + 1)]
    public void Validate_InvalidPaging_Fails(int page, int pageSize)
    {
        Assert.False(validator.Validate(new ListTeachersQuery(null, page, pageSize)).IsValid);
    }
}

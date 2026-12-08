using EducationPlatform.Application.Catalog.Models;
using EducationPlatform.Application.Catalog.UseCases.Queries.GetCatalogCourses;

namespace EducationPlatform.UnitTests.Application.Catalog;

/// <summary>data-model.md GetCatalogCoursesQuery.PageNumber and GetCatalogCoursesQuery.PageSize.</summary>
public sealed class GetCatalogCoursesQueryValidatorTests
{
    private readonly GetCatalogCoursesQueryValidator validator = new();

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_PageNumberBelowOne_Fails(int pageNumber)
    {
        var result = validator.Validate(new GetCatalogCoursesQuery(pageNumber, 20));

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(GetCatalogCoursesQuery.PageNumber));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void Validate_PageSizeOutsideOneToHundred_Fails(int pageSize)
    {
        var result = validator.Validate(new GetCatalogCoursesQuery(1, pageSize));

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(GetCatalogCoursesQuery.PageSize));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(1, 100)]
    [InlineData(7, 20)]
    public void Validate_ValidPaging_Passes(int pageNumber, int pageSize)
    {
        Assert.True(validator.Validate(new GetCatalogCoursesQuery(pageNumber, pageSize)).IsValid);
    }

    [Fact]
    public void Validate_SearchOver200CharactersAfterTrimming_Fails()
    {
        var result = validator.Validate(new GetCatalogCoursesQuery(1, 20, new string('a', 201)));

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(GetCatalogCoursesQuery.Search));
    }

    [Fact]
    public void Validate_Search200CharactersWithSurroundingSpaces_Passes()
    {
        var search = "  " + new string('a', 200) + "  ";

        Assert.True(validator.Validate(new GetCatalogCoursesQuery(1, 20, search)).IsValid);
    }

    [Fact]
    public void Validate_UndefinedSort_Fails()
    {
        var result = validator.Validate(new GetCatalogCoursesQuery(1, 20, Sort: (CatalogSort)99));

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(GetCatalogCoursesQuery.Sort));
    }

    [Theory]
    [InlineData(CatalogSort.NextSession)]
    [InlineData(CatalogSort.Newest)]
    [InlineData(CatalogSort.Oldest)]
    public void Validate_DefinedSort_Passes(CatalogSort sort)
    {
        Assert.True(validator.Validate(new GetCatalogCoursesQuery(1, 20, "alg", sort)).IsValid);
    }

    [Fact]
    public void Defaults_AreFirstPageOfTwenty()
    {
        var query = new GetCatalogCoursesQuery();

        Assert.Equal(1, query.PageNumber);
        Assert.Equal(20, query.PageSize);
        Assert.Null(query.Search);
        Assert.Equal(CatalogSort.NextSession, query.Sort);
    }
}

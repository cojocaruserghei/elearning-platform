using EducationPlatform.Application.Catalog.DTO;
using EducationPlatform.Application.Catalog.Interfaces;
using EducationPlatform.Application.Catalog.Models;
using EducationPlatform.Application.Catalog.UseCases.Queries.GetCatalogCourses;
using Moq;

namespace EducationPlatform.UnitTests.Application.Catalog;

public sealed class GetCatalogCoursesQueryHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    private readonly Mock<ICatalogReadRepository> repository = new();

    [Fact]
    public async Task Handle_PassesTheCurrentTimeAndMapsRowsWithAnInlineMarkdownExcerpt()
    {
        var next = Now.AddDays(2);
        var dated = new CatalogCourseRow(Guid.NewGuid(), "Algebra", "## Learn **fast**", "Maria", next, 3);
        var undated = new CatalogCourseRow(Guid.NewGuid(), "Art", null, "Ion", null, 0);

        repository
            .Setup(x => x.GetPageAsync(Now, CatalogListFilter.None, 2, 5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(([dated, undated], 7));

        var result = await CreateHandler().Handle(new GetCatalogCoursesQuery(2, 5), CancellationToken.None);

        var page = result.Page;
        Assert.Equal(7, page.TotalCount);
        Assert.Equal(2, page.PageNumber);
        Assert.Equal(5, page.PageSize);
        Assert.Equal(2, page.TotalPages);
        Assert.Collection(
            page.Items,
            item => Assert.Equal(new CatalogCourseSummary(dated.Id, "Algebra", "Learn **fast**", "Maria", next, 3), item),
            item => Assert.Equal(new CatalogCourseSummary(undated.Id, "Art", null, "Ion", null, 0), item));
    }

    [Fact]
    public async Task Handle_EmptyCatalog_ReturnsAnEmptyPage()
    {
        repository
            .Setup(x => x.GetPageAsync(Now, CatalogListFilter.None, 1, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync(([], 0));

        var result = await CreateHandler().Handle(new GetCatalogCoursesQuery(), CancellationToken.None);

        Assert.Empty(result.Page.Items);
        Assert.Equal(0, result.Page.TotalCount);
        Assert.Equal(0, result.Page.TotalPages);
    }

    [Theory]
    [InlineData("  alg  ", "alg", CatalogSort.Oldest)]
    [InlineData("Popescu", "Popescu", CatalogSort.Newest)]
    [InlineData("   ", null, CatalogSort.NextSession)]
    [InlineData(null, null, CatalogSort.NextSession)]
    public async Task Handle_BuildsTheFilterWithATrimmedSearch(string? search, string? expected, CatalogSort sort)
    {
        repository
            .Setup(x => x.GetPageAsync(
                Now,
                It.IsAny<CatalogListFilter>(),
                1,
                20,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(([], 0));

        await CreateHandler().Handle(new GetCatalogCoursesQuery(1, 20, search, sort), CancellationToken.None);

        repository.Verify(x => x.GetPageAsync(
            Now,
            new CatalogListFilter(expected, sort),
            1,
            20,
            It.IsAny<CancellationToken>()));
    }

    private GetCatalogCoursesQueryHandler CreateHandler() =>
        new(repository.Object, new CatalogTestClock(Now));
}

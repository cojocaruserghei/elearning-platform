using EducationPlatform.Application.Catalog.DTO;
using EducationPlatform.Application.Catalog.Interfaces;
using EducationPlatform.Application.Catalog.UseCases.Queries.GetCatalogCourses;
using Moq;

namespace EducationPlatform.UnitTests.Application.Catalog;

public sealed class GetCatalogCoursesQueryHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    private readonly Mock<ICatalogReadRepository> repository = new();

    [Fact]
    public async Task Handle_PassesTheCurrentTimeAndMapsRowsWithAPlainTextExcerpt()
    {
        var next = Now.AddDays(2);
        var dated = new CatalogCourseRow(Guid.NewGuid(), "Algebra", "## Learn **fast**", "Maria", next, 3);
        var undated = new CatalogCourseRow(Guid.NewGuid(), "Art", null, "Ion", null, 0);

        repository
            .Setup(x => x.GetPageAsync(Now, 2, 5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(([dated, undated], 7));

        var result = await CreateHandler().Handle(new GetCatalogCoursesQuery(2, 5), CancellationToken.None);

        var page = result.Page;
        Assert.Equal(7, page.TotalCount);
        Assert.Equal(2, page.PageNumber);
        Assert.Equal(5, page.PageSize);
        Assert.Equal(2, page.TotalPages);
        Assert.Collection(
            page.Items,
            item => Assert.Equal(new CatalogCourseSummary(dated.Id, "Algebra", "Learn fast", "Maria", next, 3), item),
            item => Assert.Equal(new CatalogCourseSummary(undated.Id, "Art", null, "Ion", null, 0), item));
    }

    [Fact]
    public async Task Handle_EmptyCatalog_ReturnsAnEmptyPage()
    {
        repository
            .Setup(x => x.GetPageAsync(Now, 1, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync(([], 0));

        var result = await CreateHandler().Handle(new GetCatalogCoursesQuery(), CancellationToken.None);

        Assert.Empty(result.Page.Items);
        Assert.Equal(0, result.Page.TotalCount);
        Assert.Equal(0, result.Page.TotalPages);
    }

    private GetCatalogCoursesQueryHandler CreateHandler() =>
        new(repository.Object, new CatalogTestClock(Now));
}

using EducationPlatform.Application.Catalog.DTO;
using EducationPlatform.Application.Catalog.Interfaces;
using EducationPlatform.Application.Catalog.UseCases.Queries.GetCatalogCourse;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.Catalog;

public sealed class GetCatalogCourseQueryHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    private readonly Mock<ICatalogReadRepository> repository = new();

    [Fact]
    public async Task Handle_PublishedCourse_ReturnsItsDetails()
    {
        var courseId = Guid.NewGuid();
        var details = new CatalogCourseDetails(
            courseId,
            "Algebra",
            "## Full *Markdown*",
            "Maria",
            Now.AddDays(1),
            [new CatalogSession(Guid.NewGuid(), "Week 1", Now.AddDays(1), Now.AddDays(1).AddHours(1), CourseSessionStatus.Scheduled)]);

        repository
            .Setup(x => x.GetPublishedCourseAsync(courseId, Now, It.IsAny<CancellationToken>()))
            .ReturnsAsync(details);

        var result = await CreateHandler().Handle(new GetCatalogCourseQuery(courseId), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Same(details, result.Course);
        Assert.Null(result.Error);
    }

    // 006 FR-006: unknown, Draft and Archived courses all come back from the repository as null.
    [Fact]
    public async Task Handle_NotPublishedOrUnknown_ReturnsNotFound()
    {
        repository
            .Setup(x => x.GetPublishedCourseAsync(It.IsAny<Guid>(), Now, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CatalogCourseDetails?)null);

        var result = await CreateHandler().Handle(new GetCatalogCourseQuery(Guid.NewGuid()), CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(GetCatalogCourseError.NotFound, result.Error);
    }

    private GetCatalogCourseQueryHandler CreateHandler() =>
        new(repository.Object, new CatalogTestClock(Now));
}

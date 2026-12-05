using EducationPlatform.Application.Catalog.DTO;
using EducationPlatform.Application.Catalog.Interfaces;
using MediatR;

namespace EducationPlatform.Application.Catalog.UseCases.Queries.GetCatalogCourses;

public sealed class GetCatalogCoursesQueryHandler(
    ICatalogReadRepository catalogReadRepository,
    TimeProvider timeProvider)
    : IRequestHandler<GetCatalogCoursesQuery, GetCatalogCoursesResult>
{
    public async Task<GetCatalogCoursesResult> Handle(
        GetCatalogCoursesQuery request,
        CancellationToken cancellationToken)
    {
        var (rows, totalCount) = await catalogReadRepository.GetPageAsync(
            timeProvider.GetUtcNow(),
            request.PageNumber,
            request.PageSize,
            cancellationToken);

        var items = rows
            .Select(row => new CatalogCourseSummary(
                row.Id,
                row.Title,
                MarkdownExcerpt.From(row.Description),
                row.TeacherDisplayName,
                row.NextSessionStartsAt,
                row.UpcomingSessionCount))
            .ToList();

        return new GetCatalogCoursesResult(
            new CatalogCoursePage(items, totalCount, request.PageNumber, request.PageSize));
    }
}

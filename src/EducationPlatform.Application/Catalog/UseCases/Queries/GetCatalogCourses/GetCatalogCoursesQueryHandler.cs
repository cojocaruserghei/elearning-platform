using EducationPlatform.Application.Catalog.DTO;
using EducationPlatform.Application.Catalog.Interfaces;
using EducationPlatform.Application.Catalog.Models;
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
        // 020: an empty search means none.
        var filter = new CatalogListFilter(
            string.IsNullOrWhiteSpace(request.Search) ? null : request.Search.Trim(),
            request.Sort);

        var (rows, totalCount) = await catalogReadRepository.GetPageAsync(
            timeProvider.GetUtcNow(),
            filter,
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
                row.UpcomingSessionCount,
                row.CoverId))
            .ToList();

        return new GetCatalogCoursesResult(
            new CatalogCoursePage(items, totalCount, request.PageNumber, request.PageSize));
    }
}

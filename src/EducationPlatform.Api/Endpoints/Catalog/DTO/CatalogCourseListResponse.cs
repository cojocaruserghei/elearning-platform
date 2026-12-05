using EducationPlatform.Application.Catalog.DTO;

namespace EducationPlatform.Api.Endpoints.Catalog.DTO;

public sealed record CatalogCourseListResponse(
    IReadOnlyList<CatalogCourseItemResponse> Items,
    int TotalCount,
    int PageNumber,
    int PageSize,
    int TotalPages)
{
    public static CatalogCourseListResponse From(CatalogCoursePage page) =>
        new(
            page.Items.Select(CatalogCourseItemResponse.From).ToList(),
            page.TotalCount,
            page.PageNumber,
            page.PageSize,
            page.TotalPages);
}

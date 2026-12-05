using FastEndpoints;

namespace EducationPlatform.Api.Endpoints.Catalog.DTO;

public sealed class GetCatalogCoursesRequest
{
    [BindFrom("page")]
    public int PageNumber { get; set; } = 1;

    public int PageSize { get; set; } = 20;
}

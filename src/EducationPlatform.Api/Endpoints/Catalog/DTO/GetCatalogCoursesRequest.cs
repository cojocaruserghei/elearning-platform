using FastEndpoints;

namespace EducationPlatform.Api.Endpoints.Catalog.DTO;

public sealed class GetCatalogCoursesRequest
{
    [BindFrom("page")]
    public int PageNumber { get; set; } = 1;

    public int PageSize { get; set; } = 20;

    // 020 contracts/catalog-list-api.md: matches the title or the teacher's display name.
    public string? Search { get; set; }

    // 020: "next" (the default), "newest" or "oldest", case ignored.
    public string? Sort { get; set; }
}

namespace EducationPlatform.Application.Catalog.DTO;

/// <summary>One page of the public catalog (006 FR-004). See data-model.md CatalogCoursePage.</summary>
public sealed record CatalogCoursePage(
    IReadOnlyList<CatalogCourseSummary> Items,
    int TotalCount,
    int PageNumber,
    int PageSize)
{
    public int TotalPages =>
        (int)Math.Ceiling((double)TotalCount / PageSize);
}

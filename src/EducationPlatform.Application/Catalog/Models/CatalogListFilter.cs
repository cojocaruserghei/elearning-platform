namespace EducationPlatform.Application.Catalog.Models;

/// <summary>Narrows and orders the Published courses of the catalog (020 data-model.md).</summary>
/// <param name="Search">
/// Trimmed text, found anywhere in the title or the teacher's display name, ignoring letter case and accents;
/// null means none.
/// </param>
/// <param name="Sort">The order; next session by default.</param>
public sealed record CatalogListFilter(
    string? Search = null,
    CatalogSort Sort = CatalogSort.NextSession)
{
    public static CatalogListFilter None { get; } = new();
}

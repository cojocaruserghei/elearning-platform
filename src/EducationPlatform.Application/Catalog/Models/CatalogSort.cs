namespace EducationPlatform.Application.Catalog.Models;

/// <summary>The order of the public catalog (020 data-model.md). Every order ends with the course Id.</summary>
public enum CatalogSort
{
    /// <summary>Soonest upcoming session first, undated courses last, then title (006 FR-004, the default).</summary>
    NextSession = 1,

    /// <summary>Created most recently first.</summary>
    Newest = 2,

    /// <summary>Created longest ago first.</summary>
    Oldest = 3
}

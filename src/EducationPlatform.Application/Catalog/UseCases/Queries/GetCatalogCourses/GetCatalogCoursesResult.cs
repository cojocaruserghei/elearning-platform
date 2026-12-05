using EducationPlatform.Application.Catalog.DTO;

namespace EducationPlatform.Application.Catalog.UseCases.Queries.GetCatalogCourses;

/// <summary>The catalog list always succeeds, possibly with an empty page.</summary>
public sealed record GetCatalogCoursesResult(CatalogCoursePage Page);

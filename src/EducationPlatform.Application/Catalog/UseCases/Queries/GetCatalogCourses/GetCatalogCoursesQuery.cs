using EducationPlatform.Application.Catalog.Models;
using MediatR;

namespace EducationPlatform.Application.Catalog.UseCases.Queries.GetCatalogCourses;

/// <summary>One page of the public catalog (006 User Story 1). Anyone may run it.</summary>
/// <param name="Search">Matches the course title or the teacher's display name (020 contracts/catalog-list-api.md).</param>
/// <param name="Sort">Next session by default (020).</param>
public sealed record GetCatalogCoursesQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? Search = null,
    CatalogSort Sort = CatalogSort.NextSession) : IRequest<GetCatalogCoursesResult>;

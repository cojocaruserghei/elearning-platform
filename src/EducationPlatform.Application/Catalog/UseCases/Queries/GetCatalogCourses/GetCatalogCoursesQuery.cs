using MediatR;

namespace EducationPlatform.Application.Catalog.UseCases.Queries.GetCatalogCourses;

/// <summary>One page of the public catalog (006 User Story 1). Anyone may run it.</summary>
public sealed record GetCatalogCoursesQuery(
    int PageNumber = 1,
    int PageSize = 20) : IRequest<GetCatalogCoursesResult>;

using MediatR;

namespace EducationPlatform.Application.Catalog.UseCases.Queries.GetCatalogCourse;

/// <summary>One Published course with its public schedule (006 User Story 2). Anyone may run it.</summary>
public sealed record GetCatalogCourseQuery(Guid CourseId) : IRequest<GetCatalogCourseResult>;

using MediatR;

namespace EducationPlatform.Application.Courses.Materials.UseCases.Queries.GetCourseMaterials;

public sealed record GetCourseMaterialsQuery(Guid CourseId) : IRequest<GetCourseMaterialsResult>;

using MediatR;

namespace EducationPlatform.Application.Courses.Materials.UseCases.Commands.DeleteCourseMaterial;

public sealed record DeleteCourseMaterialCommand(Guid CourseId, Guid MaterialId) : IRequest<DeleteCourseMaterialResult>;

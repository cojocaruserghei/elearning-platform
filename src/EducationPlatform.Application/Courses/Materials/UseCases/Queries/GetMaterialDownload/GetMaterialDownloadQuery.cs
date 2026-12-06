using MediatR;

namespace EducationPlatform.Application.Courses.Materials.UseCases.Queries.GetMaterialDownload;

public sealed record GetMaterialDownloadQuery(Guid CourseId, Guid MaterialId) : IRequest<GetMaterialDownloadResult>;

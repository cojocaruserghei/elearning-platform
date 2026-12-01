using EducationPlatform.Domain.Entities;
using MediatR;

namespace EducationPlatform.Application.Courses.UseCases.Queries.GetCourseById;

public sealed record GetCourseByIdQuery(Guid Id) : IRequest<Course?>;

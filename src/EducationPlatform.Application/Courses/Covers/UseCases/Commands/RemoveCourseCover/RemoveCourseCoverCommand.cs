using MediatR;

namespace EducationPlatform.Application.Courses.Covers.UseCases.Commands.RemoveCourseCover;

public sealed record RemoveCourseCoverCommand(Guid CourseId) : IRequest<RemoveCourseCoverResult>;

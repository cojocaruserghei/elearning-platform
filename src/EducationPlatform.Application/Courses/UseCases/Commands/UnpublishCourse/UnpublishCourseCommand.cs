using MediatR;

namespace EducationPlatform.Application.Courses.UseCases.Commands.UnpublishCourse;

public sealed record UnpublishCourseCommand(Guid Id) : IRequest<UnpublishCourseResult>;

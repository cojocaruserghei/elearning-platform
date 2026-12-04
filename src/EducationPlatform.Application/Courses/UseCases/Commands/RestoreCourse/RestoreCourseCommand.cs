using MediatR;

namespace EducationPlatform.Application.Courses.UseCases.Commands.RestoreCourse;

public sealed record RestoreCourseCommand(Guid Id)
    : IRequest<RestoreCourseResult>;

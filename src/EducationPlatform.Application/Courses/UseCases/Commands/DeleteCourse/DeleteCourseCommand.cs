using MediatR;

namespace EducationPlatform.Application.Courses.UseCases.Commands.DeleteCourse;

public sealed record DeleteCourseCommand(Guid Id)
    : IRequest<DeleteCourseResult>;

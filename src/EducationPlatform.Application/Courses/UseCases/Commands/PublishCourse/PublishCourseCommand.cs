using MediatR;

namespace EducationPlatform.Application.Courses.UseCases.Commands.PublishCourse;

public sealed record PublishCourseCommand(Guid Id)
    : IRequest<PublishCourseResult>;

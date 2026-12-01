using MediatR;

namespace EducationPlatform.Application.Courses.UseCases.Commands.ArchiveCourse;

public sealed record ArchiveCourseCommand(Guid Id)
    : IRequest<ArchiveCourseResult>;

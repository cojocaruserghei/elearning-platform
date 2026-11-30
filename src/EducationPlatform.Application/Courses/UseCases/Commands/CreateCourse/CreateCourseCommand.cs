using MediatR;

namespace EducationPlatform.Application.Courses.UseCases.Commands.CreateCourse;

public sealed record CreateCourseCommand(
    string Title,
    string? Description,
    Guid? TeacherId) : IRequest<CreateCourseResult>;

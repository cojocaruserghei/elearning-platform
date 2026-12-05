using MediatR;

namespace EducationPlatform.Application.Enrollments.UseCases.Commands.RemoveStudentFromCourse;

public sealed record RemoveStudentFromCourseCommand(Guid CourseId, Guid StudentId)
    : IRequest<RemoveStudentFromCourseResult>;

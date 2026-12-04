using MediatR;

namespace EducationPlatform.Application.Courses.UseCases.Commands.ReassignCourseTeacher;

public sealed record ReassignCourseTeacherCommand(
    Guid Id,
    Guid TeacherId) : IRequest<ReassignCourseTeacherResult>;

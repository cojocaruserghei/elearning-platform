using MediatR;

namespace EducationPlatform.Application.CourseSessions.UseCases.Commands.StartCourseSession;

public sealed record StartCourseSessionCommand(
    Guid CourseId,
    Guid SessionId) : IRequest<StartCourseSessionResult>;

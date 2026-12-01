using MediatR;

namespace EducationPlatform.Application.CourseSessions.UseCases.Commands.CompleteCourseSession;

public sealed record CompleteCourseSessionCommand(
    Guid CourseId,
    Guid SessionId) : IRequest<CompleteCourseSessionResult>;

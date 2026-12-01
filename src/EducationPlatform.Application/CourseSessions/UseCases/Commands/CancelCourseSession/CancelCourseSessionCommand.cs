using MediatR;

namespace EducationPlatform.Application.CourseSessions.UseCases.Commands.CancelCourseSession;

public sealed record CancelCourseSessionCommand(
    Guid CourseId,
    Guid SessionId) : IRequest<CancelCourseSessionResult>;

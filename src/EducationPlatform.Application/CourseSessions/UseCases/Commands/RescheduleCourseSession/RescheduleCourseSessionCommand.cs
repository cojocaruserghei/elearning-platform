using MediatR;

namespace EducationPlatform.Application.CourseSessions.UseCases.Commands.RescheduleCourseSession;

public sealed record RescheduleCourseSessionCommand(
    Guid CourseId,
    Guid SessionId,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string Reason) : IRequest<RescheduleCourseSessionResult>;

using MediatR;

namespace EducationPlatform.Application.CourseSessions.UseCases.Commands.CreateCourseSession;

public sealed record CreateCourseSessionCommand(
    Guid CourseId,
    string Title,
    string? Description,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt)
    : IRequest<CreateCourseSessionResult>;

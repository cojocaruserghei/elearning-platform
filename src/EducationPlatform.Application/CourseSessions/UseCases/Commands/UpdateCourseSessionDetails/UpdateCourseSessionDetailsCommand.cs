using MediatR;

namespace EducationPlatform.Application.CourseSessions.UseCases.Commands.UpdateCourseSessionDetails;

public sealed record UpdateCourseSessionDetailsCommand(
    Guid CourseId,
    Guid SessionId,
    string Title,
    string? Description) : IRequest<UpdateCourseSessionDetailsResult>;

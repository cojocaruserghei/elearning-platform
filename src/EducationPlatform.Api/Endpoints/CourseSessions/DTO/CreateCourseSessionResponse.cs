namespace EducationPlatform.Api.Endpoints.CourseSessions.DTO;

public sealed record CreateCourseSessionResponse(
    Guid Id,
    Guid CourseId,
    string Title,
    string? Description,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

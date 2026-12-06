namespace EducationPlatform.Api.Endpoints.CourseSessions.DTO;

public sealed record GetCourseSessionsResponse(
    IReadOnlyList<CourseSessionItemResponse> Sessions);

public sealed record CourseSessionItemResponse(
    Guid Id,
    Guid CourseId,
    string Title,
    string? Description,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    Guid? ClassroomId = null,
    bool HasChat = false);

namespace EducationPlatform.Api.Endpoints.Courses.DTO;

public sealed record CreateCourseResponse(
    Guid Id,
    string Title,
    string? Description,
    Guid TeacherId,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

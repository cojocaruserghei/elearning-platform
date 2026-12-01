namespace EducationPlatform.Api.Endpoints.Courses.DTO;

public sealed record UpdateCourseDetailsResponse(
    Guid Id,
    string Title,
    string? Description,
    Guid TeacherId,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

namespace EducationPlatform.Api.Endpoints.Courses;

public sealed record GetCourseByIdResponse(
    Guid Id,
    string Title,
    string? Description,
    Guid TeacherId,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

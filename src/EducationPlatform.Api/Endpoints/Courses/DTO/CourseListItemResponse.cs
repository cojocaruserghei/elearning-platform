namespace EducationPlatform.Api.Endpoints.Courses.DTO;

public sealed record CourseListItemResponse(
    Guid Id,
    string Title,
    string? Description,
    Guid TeacherId,
    string? TeacherDisplayName,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string? CoverUrl,
    bool? TeacherIsActive = null);

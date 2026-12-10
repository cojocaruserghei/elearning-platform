namespace EducationPlatform.Api.Endpoints.Courses.DTO;

public sealed record GetCourseByIdResponse(
    Guid Id,
    string Title,
    string? Description,
    Guid TeacherId,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string? CoverUrl = null,
    string? CoverBannerUrl = null,
    string? CoverUploadStatus = null,
    string? TeacherDisplayName = null,
    bool? TeacherIsActive = null);

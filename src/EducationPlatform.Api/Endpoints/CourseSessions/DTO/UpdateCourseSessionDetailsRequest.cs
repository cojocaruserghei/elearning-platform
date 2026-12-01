namespace EducationPlatform.Api.Endpoints.CourseSessions.DTO;

public sealed record UpdateCourseSessionDetailsRequest(
    string Title,
    string? Description);

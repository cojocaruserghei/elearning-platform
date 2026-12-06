namespace EducationPlatform.Api.Endpoints.CourseSessions.DTO;

public sealed record GetMyCourseSessionsResponse(
    IReadOnlyList<MyCourseSessionItemResponse> Sessions);

public sealed record MyCourseSessionItemResponse(
    Guid Id,
    Guid CourseId,
    string CourseTitle,
    string TeacherDisplayName,
    string Title,
    string? Description,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string Status,
    Guid? LiveClassroomId,
    bool IsTeaching);

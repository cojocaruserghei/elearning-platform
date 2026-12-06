namespace EducationPlatform.Api.Endpoints.CourseSessions.DTO;

/// <summary>016 contracts/live-sessions-api.md.</summary>
public sealed record GetLiveCourseSessionsResponse(
    IReadOnlyList<LiveCourseSessionResponse> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

public sealed record LiveCourseSessionResponse(
    Guid SessionId,
    Guid CourseId,
    string CourseTitle,
    string SessionTitle,
    Guid TeacherId,
    string? TeacherDisplayName,
    DateTimeOffset ScheduledStartsAt,
    DateTimeOffset ScheduledEndsAt,
    DateTimeOffset StartedAt,
    Guid LiveClassroomId);

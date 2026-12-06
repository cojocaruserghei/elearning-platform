namespace EducationPlatform.Api.Endpoints.LiveClassrooms.DTO;

public sealed record GetLiveClassroomResponse(
    Guid Id,
    Guid CourseSessionId,
    string CourseTitle,
    string SessionTitle,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string ClassroomStatus,
    string SessionStatus,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ClosedAt,
    bool IsRecording = false,
    Guid CourseId = default,
    bool IsModerator = false,
    bool IsCourseTeacher = false);

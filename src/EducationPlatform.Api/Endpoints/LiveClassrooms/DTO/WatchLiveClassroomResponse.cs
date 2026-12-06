namespace EducationPlatform.Api.Endpoints.LiveClassrooms.DTO;

/// <summary>016 contracts/classroom-watch-api.md. Never logged.</summary>
public sealed record WatchLiveClassroomResponse(
    string ServerUrl,
    string AccessToken,
    DateTimeOffset ExpiresAt,
    Guid ClassroomId,
    Guid CourseId,
    Guid SessionId,
    string CourseTitle,
    string SessionTitle,
    DateTimeOffset StartedAt);

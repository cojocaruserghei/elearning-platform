namespace EducationPlatform.Api.Endpoints.CourseSessions.DTO;

/// <summary><c>GET /api/me/live-now</c> (018 contracts/live-now-api.md).</summary>
public sealed record GetMyLiveNowResponse(
    DateTimeOffset ServerNow,
    IReadOnlyList<LiveNowLiveItemResponse> Live,
    IReadOnlyList<LiveNowUpcomingItemResponse> Upcoming);

public sealed record LiveNowLiveItemResponse(
    Guid SessionId,
    Guid CourseId,
    string CourseTitle,
    string SessionTitle,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    DateTimeOffset StartedAt,
    Guid LiveClassroomId,
    bool IsTeaching);

/// <param name="StartWindowOpensAt">From when the teacher may start it (003 FR-005a); the UI shows Start from then.</param>
public sealed record LiveNowUpcomingItemResponse(
    Guid SessionId,
    Guid CourseId,
    string CourseTitle,
    string SessionTitle,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    DateTimeOffset StartWindowOpensAt,
    bool IsTeaching);

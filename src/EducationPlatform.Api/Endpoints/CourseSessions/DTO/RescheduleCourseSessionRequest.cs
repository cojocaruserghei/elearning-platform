namespace EducationPlatform.Api.Endpoints.CourseSessions.DTO;

public sealed record RescheduleCourseSessionRequest(
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string Reason);

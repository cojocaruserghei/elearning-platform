namespace EducationPlatform.Api.Endpoints.CourseSessions.DTO;

public sealed record CreateCourseSessionRequest
{
    public Guid CourseId { get; init; }

    public string Title { get; init; } = string.Empty;

    public string? Description { get; init; }

    public DateTimeOffset StartsAt { get; init; }

    public DateTimeOffset EndsAt { get; init; }
}

namespace EducationPlatform.Api.Endpoints.Enrollments.DTO;

public sealed record CourseRosterEntryResponse(
    Guid StudentId,
    string DisplayName,
    string? Email,
    string Status,
    DateTimeOffset EnrolledAt,
    DateTimeOffset? WithdrawnAt,
    bool IsBlocked);

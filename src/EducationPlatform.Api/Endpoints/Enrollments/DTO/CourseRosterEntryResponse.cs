namespace EducationPlatform.Api.Endpoints.Enrollments.DTO;

/// <summary>One roster row. <see cref="AvatarUrl"/> (014) is signed, or null for initials.</summary>
public sealed record CourseRosterEntryResponse(
    Guid StudentId,
    string DisplayName,
    string? Email,
    string Status,
    DateTimeOffset EnrolledAt,
    DateTimeOffset? WithdrawnAt,
    bool IsBlocked,
    string? AvatarUrl);

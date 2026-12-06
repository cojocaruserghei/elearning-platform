using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Enrollments.DTO;

/// <summary>One row of a course roster (FR-009c). <see cref="Email"/> is only filled in for admins.</summary>
public sealed record CourseRosterEntry(
    Guid StudentId,
    string DisplayName,
    string? Email,
    EnrollmentStatus Status,
    DateTimeOffset EnrolledAt,
    DateTimeOffset? WithdrawnAt,
    bool IsBlocked,
    string? AvatarKey = null);

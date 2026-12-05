using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.CourseSessions.DTO;

/// <summary>
/// Sessions whose <c>StartsAt</c> is in [<see cref="From"/>, <see cref="To"/>), optionally with one status
/// (003 FR-013).
/// </summary>
public sealed record CourseSessionRange(
    DateTimeOffset From,
    DateTimeOffset To,
    CourseSessionStatus? Status);

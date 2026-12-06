using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.CourseSessions.DTO;

/// <summary>
/// Sessions whose <c>StartsAt</c> is in [<see cref="From"/>, <see cref="To"/>) and whose status is one of
/// <see cref="Statuses"/>; an empty list means every status (003 FR-013, 010 research R1).
/// </summary>
public sealed record CourseSessionRange(
    DateTimeOffset From,
    DateTimeOffset To,
    IReadOnlyCollection<CourseSessionStatus> Statuses);

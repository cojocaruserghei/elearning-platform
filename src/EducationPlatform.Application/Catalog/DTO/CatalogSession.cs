using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Catalog.DTO;

/// <summary>
/// One row of the public schedule: Scheduled or Live only, with no description or live classroom ID
/// (006 FR-005). See data-model.md CatalogSession.
/// </summary>
public sealed record CatalogSession(
    Guid Id,
    string Title,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    CourseSessionStatus Status);

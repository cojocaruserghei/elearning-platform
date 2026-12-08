namespace EducationPlatform.Application.Catalog.DTO;

/// <summary>One Published course with its public schedule (006 FR-005). See data-model.md CatalogCourseDetails.</summary>
public sealed record CatalogCourseDetails(
    Guid Id,
    string Title,
    string? Description,
    string TeacherDisplayName,
    DateTimeOffset? NextSessionStartsAt,
    IReadOnlyList<CatalogSession> Sessions,
    Guid? CoverId = null);

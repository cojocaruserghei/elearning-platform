namespace EducationPlatform.Application.Catalog.DTO;

/// <summary>One item of the public catalog list (006 FR-002). See data-model.md CatalogCourseSummary.</summary>
public sealed record CatalogCourseSummary(
    Guid Id,
    string Title,
    string? Excerpt,
    string TeacherDisplayName,
    DateTimeOffset? NextSessionStartsAt,
    int UpcomingSessionCount,
    Guid? CoverId = null);

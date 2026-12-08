namespace EducationPlatform.Application.Catalog.DTO;

/// <summary>
/// A catalog list row as the repository reads it: the raw Markdown description instead of the excerpt,
/// which the handler builds (006 research R5).
/// </summary>
public sealed record CatalogCourseRow(
    Guid Id,
    string Title,
    string? Description,
    string TeacherDisplayName,
    DateTimeOffset? NextSessionStartsAt,
    int UpcomingSessionCount,
    Guid? CoverId = null);

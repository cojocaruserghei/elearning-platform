using EducationPlatform.Application.Catalog.DTO;

namespace EducationPlatform.Api.Endpoints.Catalog.DTO;

/// <summary>
/// One catalog list item. Public: no teacher ID, email or enrollment data (006 FR-007).
/// </summary>
public sealed record CatalogCourseItemResponse(
    Guid Id,
    string Title,
    string? Excerpt,
    string TeacherDisplayName,
    DateTimeOffset? NextSessionStartsAt,
    int UpcomingSessionCount)
{
    public static CatalogCourseItemResponse From(CatalogCourseSummary course) =>
        new(
            course.Id,
            course.Title,
            course.Excerpt,
            course.TeacherDisplayName,
            course.NextSessionStartsAt,
            course.UpcomingSessionCount);
}

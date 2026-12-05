using EducationPlatform.Application.Catalog.DTO;

namespace EducationPlatform.Api.Endpoints.Catalog.DTO;

/// <summary>One Published course with its public schedule (006 FR-005, FR-007).</summary>
public sealed record CatalogCourseDetailsResponse(
    Guid Id,
    string Title,
    string? Description,
    string TeacherDisplayName,
    DateTimeOffset? NextSessionStartsAt,
    IReadOnlyList<CatalogSessionResponse> Sessions)
{
    public static CatalogCourseDetailsResponse From(CatalogCourseDetails course) =>
        new(
            course.Id,
            course.Title,
            course.Description,
            course.TeacherDisplayName,
            course.NextSessionStartsAt,
            course.Sessions.Select(CatalogSessionResponse.From).ToList());
}

using EducationPlatform.Application.Catalog.DTO;

namespace EducationPlatform.Application.Catalog.Interfaces;

/// <summary>
/// Read-only access to the public catalog (006). Only Published courses are ever returned. The next
/// session is the earliest Scheduled session that starts after <c>now</c> (FR-003); Live sessions never
/// count.
/// </summary>
public interface ICatalogReadRepository
{
    /// <summary>
    /// One page of Published courses, sorted by next session (undated last), then title, then ID (FR-004).
    /// </summary>
    Task<(IReadOnlyList<CatalogCourseRow> Items, int TotalCount)> GetPageAsync(
        DateTimeOffset now,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// One Published course with its Scheduled and Live sessions, or null when the course is unknown or
    /// not Published (FR-006).
    /// </summary>
    Task<CatalogCourseDetails?> GetPublishedCourseAsync(
        Guid courseId,
        DateTimeOffset now,
        CancellationToken cancellationToken = default);
}

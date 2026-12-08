using EducationPlatform.Application.Catalog.DTO;
using EducationPlatform.Application.Catalog.Models;

namespace EducationPlatform.Application.Catalog.Interfaces;

/// <summary>
/// Read-only access to the public catalog (006). Only Published courses are ever returned. The next
/// session is the earliest Scheduled session that starts after <c>now</c> (FR-003); Live sessions never
/// count.
/// </summary>
public interface ICatalogReadRepository
{
    /// <summary>
    /// One page of Published courses that match <paramref name="filter"/>'s search, in its order: by next
    /// session (undated last), then title, then ID (FR-004), or by creation date then ID (020).
    /// </summary>
    Task<(IReadOnlyList<CatalogCourseRow> Items, int TotalCount)> GetPageAsync(
        DateTimeOffset now,
        CatalogListFilter filter,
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

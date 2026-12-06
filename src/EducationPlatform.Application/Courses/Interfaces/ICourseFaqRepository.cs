using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Courses.Interfaces;

/// <summary>Course FAQ entries (spec 012 data-model.md).</summary>
public interface ICourseFaqRepository
{
    /// <summary>Tracked, ordered by <c>SortOrder</c>, then <c>CreatedAt</c>.</summary>
    Task<IReadOnlyList<CourseFaqItem>> ListAsync(Guid courseId, CancellationToken cancellationToken = default);

    /// <summary>Tracked. Null when missing or in another course.</summary>
    Task<CourseFaqItem?> GetByIdAsync(Guid courseId, Guid itemId, CancellationToken cancellationToken = default);

    Task<int> CountAsync(Guid courseId, CancellationToken cancellationToken = default);

    /// <summary>The highest <c>SortOrder</c> in the course, or -1 when it has no entries.</summary>
    Task<int> GetMaxSortOrderAsync(Guid courseId, CancellationToken cancellationToken = default);

    Task AddAsync(CourseFaqItem item, CancellationToken cancellationToken = default);

    void Remove(CourseFaqItem item);
}

using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Courses.Interfaces;

/// <summary>Course materials (spec 012 data-model.md).</summary>
public interface ICourseMaterialRepository
{
    Task AddAsync(CourseMaterial material, CancellationToken cancellationToken = default);

    /// <summary>Tracked. Null when missing or in another course.</summary>
    Task<CourseMaterial?> GetByIdAsync(
        Guid courseId,
        Guid materialId,
        CancellationToken cancellationToken = default);

    /// <summary>Tracked, by ID only. For background jobs.</summary>
    Task<CourseMaterial?> GetByIdAsync(Guid materialId, CancellationToken cancellationToken = default);

    /// <summary>Newest first. <paramref name="cleanOnly"/> keeps only Clean materials (students).</summary>
    Task<IReadOnlyList<CourseMaterial>> ListAsync(
        Guid courseId,
        bool cleanOnly,
        CancellationToken cancellationToken = default);

    /// <summary>The bytes of the course's Pending and Clean materials (FR-004).</summary>
    Task<long> GetUsageBytesAsync(Guid courseId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Locks the course's materials until the transaction ends, sums the usage again and returns whether
    /// <paramref name="sizeBytes"/> still fits in <paramref name="quotaBytes"/> (research R5). Must run inside
    /// <c>IUnitOfWork.ExecuteInTransactionAsync</c>.
    /// </summary>
    Task<bool> ReserveQuotaAsync(
        Guid courseId,
        long sizeBytes,
        long quotaBytes,
        CancellationToken cancellationToken = default);

    /// <summary>Pending materials uploaded before <paramref name="before"/>, oldest first.</summary>
    Task<IReadOnlyList<CourseMaterial>> ListPendingOlderThanAsync(
        DateTimeOffset before,
        int limit,
        CancellationToken cancellationToken = default);

    void Remove(CourseMaterial material);
}

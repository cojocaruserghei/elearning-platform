using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.Infrastructure.Persistence.Repositories;

public sealed class CourseMaterialRepository(EducationPlatformDbContext dbContext) : ICourseMaterialRepository
{
    public async Task AddAsync(CourseMaterial material, CancellationToken cancellationToken = default)
    {
        await dbContext.CourseMaterials.AddAsync(material, cancellationToken);
    }

    public Task<CourseMaterial?> GetByIdAsync(
        Guid courseId,
        Guid materialId,
        CancellationToken cancellationToken = default) =>
        dbContext.CourseMaterials.SingleOrDefaultAsync(
            material => material.Id == materialId && material.CourseId == courseId,
            cancellationToken);

    public Task<CourseMaterial?> GetByIdAsync(Guid materialId, CancellationToken cancellationToken = default) =>
        dbContext.CourseMaterials.SingleOrDefaultAsync(material => material.Id == materialId, cancellationToken);

    public async Task<IReadOnlyList<CourseMaterial>> ListAsync(
        Guid courseId,
        bool cleanOnly,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.CourseMaterials
            .AsNoTracking()
            .Where(material => material.CourseId == courseId);

        if (cleanOnly)
        {
            query = query.Where(material => material.ScanStatus == ScanStatus.Clean);
        }

        return await query
            .OrderByDescending(material => material.UploadedAt)
            .ThenBy(material => material.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<long> GetUsageBytesAsync(Guid courseId, CancellationToken cancellationToken = default) =>
        dbContext.CourseMaterials
            .Where(material => material.CourseId == courseId && material.ScanStatus != ScanStatus.Infected)
            .SumAsync(material => material.SizeBytes, cancellationToken);

    public async Task<bool> ReserveQuotaAsync(
        Guid courseId,
        long sizeBytes,
        long quotaBytes,
        CancellationToken cancellationToken = default)
    {
        if (dbContext.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("ReserveQuotaAsync must run inside a transaction.");
        }

        // Held until the transaction ends, so two uploads for the last space run one after the other.
        // The key is the course ID's first 8 bytes; a collision only makes two courses wait for each other.
        var lockKey = BitConverter.ToInt64(courseId.ToByteArray(), 0);
        await dbContext.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({lockKey})", cancellationToken);

        var used = await GetUsageBytesAsync(courseId, cancellationToken);
        return used + sizeBytes <= quotaBytes;
    }

    public async Task<IReadOnlyList<CourseMaterial>> ListPendingOlderThanAsync(
        DateTimeOffset before,
        int limit,
        CancellationToken cancellationToken = default) =>
        await dbContext.CourseMaterials
            .AsNoTracking()
            .Where(material => material.ScanStatus == ScanStatus.Pending && material.UploadedAt < before)
            .OrderBy(material => material.UploadedAt)
            .Take(limit)
            .ToListAsync(cancellationToken);

    public void Remove(CourseMaterial material)
    {
        dbContext.CourseMaterials.Remove(material);
    }
}

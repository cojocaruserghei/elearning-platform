using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.Infrastructure.Persistence.Repositories;

public sealed class CourseFaqRepository(EducationPlatformDbContext dbContext) : ICourseFaqRepository
{
    public async Task<IReadOnlyList<CourseFaqItem>> ListAsync(
        Guid courseId,
        CancellationToken cancellationToken = default) =>
        await dbContext.CourseFaqItems
            .Where(item => item.CourseId == courseId)
            .OrderBy(item => item.SortOrder)
            .ThenBy(item => item.CreatedAt)
            .ThenBy(item => item.Id)
            .ToListAsync(cancellationToken);

    public Task<CourseFaqItem?> GetByIdAsync(
        Guid courseId,
        Guid itemId,
        CancellationToken cancellationToken = default) =>
        dbContext.CourseFaqItems.SingleOrDefaultAsync(
            item => item.Id == itemId && item.CourseId == courseId,
            cancellationToken);

    public Task<int> CountAsync(Guid courseId, CancellationToken cancellationToken = default) =>
        dbContext.CourseFaqItems.CountAsync(item => item.CourseId == courseId, cancellationToken);

    public async Task<int> GetMaxSortOrderAsync(Guid courseId, CancellationToken cancellationToken = default) =>
        await dbContext.CourseFaqItems
            .Where(item => item.CourseId == courseId)
            .MaxAsync(item => (int?)item.SortOrder, cancellationToken) ?? -1;

    public async Task AddAsync(CourseFaqItem item, CancellationToken cancellationToken = default)
    {
        await dbContext.CourseFaqItems.AddAsync(item, cancellationToken);
    }

    public void Remove(CourseFaqItem item)
    {
        dbContext.CourseFaqItems.Remove(item);
    }
}

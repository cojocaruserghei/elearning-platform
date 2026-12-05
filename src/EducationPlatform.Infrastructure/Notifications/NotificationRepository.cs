using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.Infrastructure.Notifications;

/// <summary>Spec 011 notifications. Every read is limited to one user (research R11).</summary>
public sealed class NotificationRepository(EducationPlatformDbContext dbContext) : INotificationRepository
{
    public async Task AddAsync(Notification notification, CancellationToken cancellationToken = default)
    {
        await dbContext.Notifications.AddAsync(notification, cancellationToken);
    }

    public async Task<Notification?> FindOpenCombinableAsync(
        Guid userId,
        NotificationType type,
        string combineKey,
        DateTimeOffset since,
        CancellationToken cancellationToken = default)
    {
        // One added earlier in this unit of work counts too.
        var local = dbContext.Notifications.Local
            .Where(notification =>
                notification.UserId == userId &&
                notification.Type == type &&
                notification.CombineKey == combineKey &&
                notification.ReadAt == null &&
                notification.CreatedAt >= since)
            .OrderByDescending(notification => notification.CreatedAt)
            .FirstOrDefault();

        if (local is not null)
        {
            return local;
        }

        return await dbContext.Notifications
            .Where(notification =>
                notification.UserId == userId &&
                notification.Type == type &&
                notification.CombineKey == combineKey &&
                notification.ReadAt == null &&
                notification.CreatedAt >= since)
            .OrderByDescending(notification => notification.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<Notification> Items, int TotalCount)> GetPageForUserAsync(
        Guid userId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Notifications
            .AsNoTracking()
            .Where(notification => notification.UserId == userId);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(notification => notification.CreatedAt)
            .ThenByDescending(notification => notification.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public Task<int> CountUnreadAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.Notifications
            .CountAsync(
                notification => notification.UserId == userId && notification.ReadAt == null,
                cancellationToken);

    public Task<Notification?> GetForUserAsync(Guid id, Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.Notifications
            .SingleOrDefaultAsync(
                notification => notification.Id == id && notification.UserId == userId,
                cancellationToken);

    public Task<int> MarkAllReadAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken = default) =>
        dbContext.Notifications
            .Where(notification => notification.UserId == userId && notification.ReadAt == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(notification => notification.ReadAt, now),
                cancellationToken);

    public async Task<IReadOnlySet<string>> GetExistingDedupKeysAsync(
        IReadOnlyCollection<string> dedupKeys,
        CancellationToken cancellationToken = default)
    {
        if (dedupKeys.Count == 0)
        {
            return new HashSet<string>(StringComparer.Ordinal);
        }

        var keys = dedupKeys.ToList();

        var existing = await dbContext.Notifications
            .AsNoTracking()
            .Where(notification => notification.DedupKey != null && keys.Contains(notification.DedupKey))
            .Select(notification => notification.DedupKey!)
            .ToListAsync(cancellationToken);

        return existing.ToHashSet(StringComparer.Ordinal);
    }

    public async Task<int> DeleteCreatedBeforeAsync(
        DateTimeOffset cutoff,
        int batchSize,
        CancellationToken cancellationToken = default)
    {
        var ids = dbContext.Notifications
            .Where(notification => notification.CreatedAt < cutoff)
            .OrderBy(notification => notification.CreatedAt)
            .Select(notification => notification.Id)
            .Take(batchSize);

        return await dbContext.Notifications
            .Where(notification => ids.Contains(notification.Id))
            .ExecuteDeleteAsync(cancellationToken);
    }
}

using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.Infrastructure.Persistence.Repositories;

public sealed class ClassroomMessageRepository(
    EducationPlatformDbContext dbContext)
    : IClassroomMessageRepository
{
    public async Task AddAsync(
        ClassroomMessage message,
        CancellationToken cancellationToken = default)
    {
        await dbContext.ClassroomMessages.AddAsync(
            message,
            cancellationToken);
    }

    public async Task<IReadOnlyList<ClassroomMessage>> GetRecentAsync(
        Guid classroomId,
        int limit,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit);

        var messages = await dbContext.ClassroomMessages
            .AsNoTracking()
            .Where(message => message.ClassroomId == classroomId)
            .OrderByDescending(message => message.SentAt)
            .ThenByDescending(message => message.Id)
            .Take(limit)
            .ToListAsync(cancellationToken);

        messages.Reverse();

        return messages;
    }

    public async Task<(IReadOnlyList<ClassroomMessage> Items, int TotalCount)> GetPageAsync(
        Guid classroomId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pageNumber);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pageSize);

        var query = dbContext.ClassroomMessages
            .AsNoTracking()
            .Where(message => message.ClassroomId == classroomId);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(message => message.SentAt)
            .ThenBy(message => message.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<IReadOnlyList<ClassroomMessage>> GetForReplayAsync(
        Guid classroomId,
        int max,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(max);

        return await dbContext.ClassroomMessages
            .AsNoTracking()
            .Where(message => message.ClassroomId == classroomId)
            .OrderBy(message => message.SentAt)
            .ThenBy(message => message.Id)
            .Take(max)
            .ToListAsync(cancellationToken);
    }
}

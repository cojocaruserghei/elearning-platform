using EducationPlatform.Application.LiveClassrooms.DTO;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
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

    public Task<ClassroomMessage?> GetByIdAsync(Guid messageId, CancellationToken cancellationToken = default) =>
        dbContext.ClassroomMessages
            .AsNoTracking()
            .SingleOrDefaultAsync(message => message.Id == messageId, cancellationToken);

    public async Task<int?> GetPositionAsync(
        Guid classroomId,
        Guid messageId,
        CancellationToken cancellationToken = default)
    {
        var target = await GetByIdAsync(messageId, cancellationToken);
        if (target is null || target.ClassroomId != classroomId)
        {
            return null;
        }

        return await dbContext.ClassroomMessages.CountAsync(
            message =>
                message.ClassroomId == classroomId &&
                (message.SentAt < target.SentAt ||
                    (message.SentAt == target.SentAt && message.Id.CompareTo(target.Id) < 0)),
            cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, SharedMaterialCard>> GetSharedMaterialCardsAsync(
        IReadOnlyCollection<Guid> materialIds,
        CancellationToken cancellationToken = default)
    {
        if (materialIds.Count == 0)
        {
            return new Dictionary<Guid, SharedMaterialCard>();
        }

        var materials = await dbContext.CourseMaterials
            .AsNoTracking()
            .Where(material => materialIds.Contains(material.Id))
            .Select(material => new
            {
                material.Id,
                material.FileName,
                material.ContentType,
                material.SizeBytes,
                material.ScanStatus
            })
            .ToListAsync(cancellationToken);

        return materials.ToDictionary(
            material => material.Id,
            material => new SharedMaterialCard(
                material.Id,
                material.FileName,
                material.ContentType,
                material.SizeBytes,
                material.ScanStatus.ToString()));
    }

    public async Task<IReadOnlyList<Guid>> GetOpenClassroomIdsSharingAsync(
        Guid materialId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ClassroomMessages
            .AsNoTracking()
            .Where(message => message.SharedMaterialId == materialId)
            .Select(message => message.ClassroomId)
            .Distinct()
            .Where(classroomId => dbContext.LiveClassrooms.Any(
                classroom => classroom.Id == classroomId && classroom.Status == LiveClassroomStatus.Open))
            .ToListAsync(cancellationToken);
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

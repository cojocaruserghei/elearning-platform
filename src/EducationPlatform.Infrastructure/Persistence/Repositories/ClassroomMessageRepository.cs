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
}

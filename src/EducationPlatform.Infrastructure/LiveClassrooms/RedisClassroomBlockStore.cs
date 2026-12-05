using EducationPlatform.Application.LiveClassrooms.Interfaces;
using StackExchange.Redis;

namespace EducationPlatform.Infrastructure.LiveClassrooms;

public sealed class RedisClassroomBlockStore(IConnectionMultiplexer redis)
    : IClassroomBlockStore
{
    private readonly RedisClassroomParticipantSet blocked = new(redis, "EducationPlatform:Blocks");

    public Task BlockAsync(Guid classroomId, Guid participantId, CancellationToken cancellationToken = default) =>
        blocked.AddAsync(classroomId, participantId, cancellationToken);

    public Task<bool> UnblockAsync(Guid classroomId, Guid participantId, CancellationToken cancellationToken = default) =>
        blocked.RemoveAsync(classroomId, participantId, cancellationToken);

    public Task<bool> IsBlockedAsync(Guid classroomId, Guid participantId, CancellationToken cancellationToken = default) =>
        blocked.ContainsAsync(classroomId, participantId, cancellationToken);

    public Task ClearAsync(Guid classroomId, CancellationToken cancellationToken = default) =>
        blocked.ClearAsync(classroomId, cancellationToken);
}

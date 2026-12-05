using EducationPlatform.Application.LiveClassrooms.Interfaces;
using StackExchange.Redis;

namespace EducationPlatform.Infrastructure.LiveClassrooms;

public sealed class RedisClassroomMediaGrantStore(IConnectionMultiplexer redis)
    : IClassroomMediaGrantStore
{
    private readonly RedisClassroomParticipantSet granted = new(redis, "EducationPlatform:MediaGrants");

    public Task<bool> GrantAsync(Guid classroomId, Guid participantId, CancellationToken cancellationToken = default) =>
        granted.AddAsync(classroomId, participantId, cancellationToken);

    public Task<bool> RevokeAsync(Guid classroomId, Guid participantId, CancellationToken cancellationToken = default) =>
        granted.RemoveAsync(classroomId, participantId, cancellationToken);

    public Task<bool> IsGrantedAsync(Guid classroomId, Guid participantId, CancellationToken cancellationToken = default) =>
        granted.ContainsAsync(classroomId, participantId, cancellationToken);

    public Task<IReadOnlyCollection<Guid>> GetGrantedAsync(Guid classroomId, CancellationToken cancellationToken = default) =>
        granted.GetAllAsync(classroomId, cancellationToken);

    public Task ClearAsync(Guid classroomId, CancellationToken cancellationToken = default) =>
        granted.ClearAsync(classroomId, cancellationToken);
}

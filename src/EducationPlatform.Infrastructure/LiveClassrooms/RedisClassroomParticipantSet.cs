using StackExchange.Redis;

namespace EducationPlatform.Infrastructure.LiveClassrooms;

/// <summary>A set of participant IDs per classroom, renewed for <see cref="ClassroomRedisKeys.StateLifetime"/> on every add.</summary>
internal sealed class RedisClassroomParticipantSet(
    IConnectionMultiplexer redis,
    string keyPrefix)
{
    private const string AddScript = """
        local added = redis.call('SADD', KEYS[1], ARGV[1])
        redis.call('EXPIRE', KEYS[1], ARGV[2])
        return added
        """;

    public async Task<bool> AddAsync(Guid classroomId, Guid participantId, CancellationToken cancellationToken)
    {
        Validate(classroomId, participantId);
        cancellationToken.ThrowIfCancellationRequested();

        var result = await redis.GetDatabase().ScriptEvaluateAsync(
            AddScript,
            [GetKey(classroomId)],
            [participantId.ToString("N"), (long)ClassroomRedisKeys.StateLifetime.TotalSeconds]);

        return (long)result == 1;
    }

    public Task<bool> RemoveAsync(Guid classroomId, Guid participantId, CancellationToken cancellationToken)
    {
        Validate(classroomId, participantId);
        cancellationToken.ThrowIfCancellationRequested();

        return redis.GetDatabase().SetRemoveAsync(GetKey(classroomId), participantId.ToString("N"));
    }

    public Task<bool> ContainsAsync(Guid classroomId, Guid participantId, CancellationToken cancellationToken)
    {
        Validate(classroomId, participantId);
        cancellationToken.ThrowIfCancellationRequested();

        return redis.GetDatabase().SetContainsAsync(GetKey(classroomId), participantId.ToString("N"));
    }

    public async Task<IReadOnlyCollection<Guid>> GetAllAsync(Guid classroomId, CancellationToken cancellationToken)
    {
        Validate(classroomId, participantId: null);
        cancellationToken.ThrowIfCancellationRequested();

        var members = await redis.GetDatabase().SetMembersAsync(GetKey(classroomId));

        return members.Select(member => Guid.Parse(member.ToString())).ToArray();
    }

    public Task ClearAsync(Guid classroomId, CancellationToken cancellationToken)
    {
        Validate(classroomId, participantId: null);
        cancellationToken.ThrowIfCancellationRequested();

        return redis.GetDatabase().KeyDeleteAsync(GetKey(classroomId));
    }

    private RedisKey GetKey(Guid classroomId) => $"{keyPrefix}:{classroomId:N}";

    private static void Validate(Guid classroomId, Guid? participantId)
    {
        if (classroomId == Guid.Empty)
        {
            throw new ArgumentException("Classroom ID cannot be empty.", nameof(classroomId));
        }

        if (participantId == Guid.Empty)
        {
            throw new ArgumentException("Participant ID cannot be empty.", nameof(participantId));
        }
    }
}

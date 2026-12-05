using EducationPlatform.Application.LiveClassrooms.DTO;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using StackExchange.Redis;

namespace EducationPlatform.Infrastructure.LiveClassrooms;

public sealed class RedisClassroomPresenceStore(
    IConnectionMultiplexer redis)
    : IClassroomPresenceStore
{
    private const string KeyPrefix = "EducationPlatform:Presence";

    private const string AddConnectionScript = """
        local added = redis.call('SADD', KEYS[1], ARGV[1])

        -- 004 Gap 6: the keys expire if the close-time sweep never runs.
        redis.call('EXPIRE', KEYS[1], ARGV[4])

        if added == 1 then
            local count = redis.call('SCARD', KEYS[1])

            if count == 1 then
                redis.call('HSET', KEYS[2], ARGV[2], ARGV[3])
                redis.call('EXPIRE', KEYS[2], ARGV[4])
            end

            if count == 1 then
                return 1
            end
        end

        return 0
        """;

    private const string RemoveConnectionScript = """
        local removed = redis.call('SREM', KEYS[1], ARGV[1])

        if removed == 1 then
            local count = redis.call('SCARD', KEYS[1])

            if count == 0 then
                redis.call('DEL', KEYS[1])
                redis.call('HDEL', KEYS[2], ARGV[2])
                return 1
            end
        end

        return 0
        """;

    public async Task<bool> AddConnectionAsync(
        Guid classroomId,
        Guid participantId,
        string displayName,
        string connectionId,
        CancellationToken cancellationToken = default)
    {
        ValidateIds(classroomId, participantId);

        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionId);

        cancellationToken.ThrowIfCancellationRequested();

        var database = redis.GetDatabase();

        var result = await database.ScriptEvaluateAsync(
            AddConnectionScript,
            [
                GetParticipantConnectionsKey(classroomId, participantId),
                GetParticipantsKey(classroomId)
            ],
            [
                connectionId,
                participantId.ToString("N"),
                displayName.Trim(),
                (long)ClassroomRedisKeys.StateLifetime.TotalSeconds
            ]);

        return (long)result == 1;
    }

    public async Task<bool> RemoveConnectionAsync(
        Guid classroomId,
        Guid participantId,
        string connectionId,
        CancellationToken cancellationToken = default)
    {
        ValidateIds(classroomId, participantId);

        ArgumentException.ThrowIfNullOrWhiteSpace(connectionId);

        cancellationToken.ThrowIfCancellationRequested();

        var database = redis.GetDatabase();

        var result = await database.ScriptEvaluateAsync(
            RemoveConnectionScript,
            [
                GetParticipantConnectionsKey(classroomId, participantId),
                GetParticipantsKey(classroomId)
            ],
            [
                connectionId,
                participantId.ToString("N")
            ]);

        return (long)result == 1;
    }

    public async Task<IReadOnlyCollection<ClassroomParticipant>>
        GetParticipantsAsync(
            Guid classroomId,
            CancellationToken cancellationToken = default)
    {
        if (classroomId == Guid.Empty)
            throw new ArgumentException(
                "Classroom ID cannot be empty.",
                nameof(classroomId));

        cancellationToken.ThrowIfCancellationRequested();

        var database = redis.GetDatabase();

        var entries = await database.HashGetAllAsync(
            GetParticipantsKey(classroomId));

        return entries
            .Select(entry => new ClassroomParticipant(
                Guid.Parse(entry.Name.ToString()),
                entry.Value.ToString()))
            .ToArray();
    }

    public async Task ClearAsync(
        Guid classroomId,
        CancellationToken cancellationToken = default)
    {
        if (classroomId == Guid.Empty)
            throw new ArgumentException(
                "Classroom ID cannot be empty.",
                nameof(classroomId));

        cancellationToken.ThrowIfCancellationRequested();

        var database = redis.GetDatabase();
        var participantsKey = GetParticipantsKey(classroomId);

        var participantIds = await database.HashKeysAsync(participantsKey);

        RedisKey[] keys =
        [
            participantsKey,
            .. participantIds.Select(participantId =>
                GetParticipantConnectionsKey(
                    classroomId,
                    Guid.Parse(participantId.ToString())))
        ];

        await database.KeyDeleteAsync(keys);
    }

    private static RedisKey GetParticipantsKey(Guid classroomId)
        => $"{KeyPrefix}:{classroomId:N}:participants";

    private static RedisKey GetParticipantConnectionsKey(
        Guid classroomId,
        Guid participantId)
        => $"{KeyPrefix}:{classroomId:N}:participant:{participantId:N}:connections";

    private static void ValidateIds(
        Guid classroomId,
        Guid participantId)
    {
        if (classroomId == Guid.Empty)
            throw new ArgumentException(
                "Classroom ID cannot be empty.",
                nameof(classroomId));

        if (participantId == Guid.Empty)
            throw new ArgumentException(
                "Participant ID cannot be empty.",
                nameof(participantId));
    }
}


using EducationPlatform.Application.LiveClassrooms.DTO;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using StackExchange.Redis;

namespace EducationPlatform.Infrastructure.LiveClassrooms;

public sealed class RedisClassroomHandRaiseStore(
    IConnectionMultiplexer redis)
    : IClassroomHandRaiseStore
{
    private const string KeyPrefix = "EducationPlatform:HandRaises";

    private const string RaiseHandScript = """
        local added = redis.call(
            'ZADD',
            KEYS[1],
            'NX',
            ARGV[1],
            ARGV[2])

        if added == 1 then
            redis.call('HSET', KEYS[2], ARGV[2], ARGV[3])

            -- 004 Gap 6: the keys expire if the close-time sweep never runs.
            redis.call('EXPIRE', KEYS[1], ARGV[4])
            redis.call('EXPIRE', KEYS[2], ARGV[4])
        end

        return added
        """;

    private const string LowerHandScript = """
        local removed = redis.call('ZREM', KEYS[1], ARGV[1])

        if removed == 1 then
            redis.call('HDEL', KEYS[2], ARGV[1])
        end

        return removed
        """;

    public async Task<bool> RaiseHandAsync(
        Guid classroomId,
        Guid participantId,
        string displayName,
        DateTimeOffset raisedAt,
        CancellationToken cancellationToken = default)
    {
        ValidateIds(classroomId, participantId);
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);

        cancellationToken.ThrowIfCancellationRequested();

        var database = redis.GetDatabase();

        var result = await database.ScriptEvaluateAsync(
            RaiseHandScript,
            [
                GetRaisedHandsKey(classroomId),
                GetDisplayNamesKey(classroomId)
            ],
            [
                raisedAt.ToUnixTimeMilliseconds(),
                participantId.ToString("N"),
                displayName.Trim(),
                (long)ClassroomRedisKeys.StateLifetime.TotalSeconds
            ]);

        return (long)result == 1;
    }

    public async Task<bool> LowerHandAsync(
        Guid classroomId,
        Guid participantId,
        CancellationToken cancellationToken = default)
    {
        ValidateIds(classroomId, participantId);

        cancellationToken.ThrowIfCancellationRequested();

        var database = redis.GetDatabase();

        var result = await database.ScriptEvaluateAsync(
            LowerHandScript,
            [
                GetRaisedHandsKey(classroomId),
                GetDisplayNamesKey(classroomId)
            ],
            [
                participantId.ToString("N")
            ]);

        return (long)result == 1;
    }

    public async Task<IReadOnlyCollection<RaisedHand>> GetRaisedHandsAsync(
        Guid classroomId,
        CancellationToken cancellationToken = default)
    {
        if (classroomId == Guid.Empty)
        {
            throw new ArgumentException(
                "Classroom ID cannot be empty.",
                nameof(classroomId));
        }

        cancellationToken.ThrowIfCancellationRequested();

        var database = redis.GetDatabase();

        var entries = await database.SortedSetRangeByRankWithScoresAsync(
            GetRaisedHandsKey(classroomId),
            order: Order.Ascending);

        if (entries.Length == 0)
            return [];

        var displayNames = await database.HashGetAllAsync(
            GetDisplayNamesKey(classroomId));

        var namesByUserId = displayNames.ToDictionary(
            entry => entry.Name.ToString(),
            entry => entry.Value.ToString());

        return entries
            .Where(entry => namesByUserId.ContainsKey(entry.Element.ToString()))
            .Select(entry => new RaisedHand(
                Guid.Parse(entry.Element.ToString()),
                namesByUserId[entry.Element.ToString()],
                DateTimeOffset.FromUnixTimeMilliseconds(
                    (long)entry.Score)))
            .ToArray();
    }

    public async Task ClearAsync(
        Guid classroomId,
        CancellationToken cancellationToken = default)
    {
        if (classroomId == Guid.Empty)
        {
            throw new ArgumentException(
                "Classroom ID cannot be empty.",
                nameof(classroomId));
        }

        cancellationToken.ThrowIfCancellationRequested();

        var database = redis.GetDatabase();

        await database.KeyDeleteAsync(
        [
            GetRaisedHandsKey(classroomId),
            GetDisplayNamesKey(classroomId)
        ]);
    }

    private static RedisKey GetRaisedHandsKey(Guid classroomId)
        => $"{KeyPrefix}:{classroomId:N}:queue";

    private static RedisKey GetDisplayNamesKey(Guid classroomId)
        => $"{KeyPrefix}:{classroomId:N}:display-names";

    private static void ValidateIds(
        Guid classroomId,
        Guid participantId)
    {
        if (classroomId == Guid.Empty)
        {
            throw new ArgumentException(
                "Classroom ID cannot be empty.",
                nameof(classroomId));
        }

        if (participantId == Guid.Empty)
        {
            throw new ArgumentException(
                "Participant ID cannot be empty.",
                nameof(participantId));
        }
    }
}

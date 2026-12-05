using EducationPlatform.Application.LiveClassrooms.Interfaces;
using StackExchange.Redis;

namespace EducationPlatform.Infrastructure.LiveClassrooms;

/// <summary>
/// Redis pub/sub, so every API instance closes the removed participant's connections it holds
/// (004 FR-011a).
/// </summary>
public sealed class RedisClassroomEvictionChannel(IConnectionMultiplexer redis)
    : IClassroomEvictionChannel
{
    private static readonly RedisChannel Channel = RedisChannel.Literal("EducationPlatform:ClassroomEvictions");

    public async Task PublishAsync(Guid classroomId, Guid participantId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await redis.GetSubscriber().PublishAsync(Channel, $"{classroomId:N}:{participantId:N}");
    }

    public async Task SubscribeAsync(Func<Guid, Guid, Task> onEviction, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(onEviction);
        cancellationToken.ThrowIfCancellationRequested();

        var queue = await redis.GetSubscriber().SubscribeAsync(Channel);

        queue.OnMessage(async message =>
        {
            var parts = message.Message.ToString().Split(':');

            if (parts.Length == 2 &&
                Guid.TryParse(parts[0], out var classroomId) &&
                Guid.TryParse(parts[1], out var participantId))
            {
                await onEviction(classroomId, participantId);
            }
        });
    }
}

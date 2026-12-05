using EducationPlatform.Infrastructure.LiveClassrooms;
using StackExchange.Redis;

namespace EducationPlatform.IntegrationTests.LiveClassrooms;

/// <summary>The Lua scripts and key expiry of the classroom stores, against a real Redis (004 T046, Gap 6).</summary>
[Collection(RedisCollection.Name)]
public sealed class RedisClassroomStoreTests(RedisFixture fixture)
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    private readonly Guid classroomId = Guid.NewGuid();
    private readonly Guid participantId = Guid.NewGuid();

    private IDatabase Database => fixture.Redis.GetDatabase();

    [Fact]
    public async Task Presence_FirstConnectionAnnouncesAndLastConnectionLeaves()
    {
        var store = new RedisClassroomPresenceStore(fixture.Redis);

        Assert.True(await store.AddConnectionAsync(classroomId, participantId, "  Sam  ", "connection-1"));
        Assert.False(await store.AddConnectionAsync(classroomId, participantId, "Sam", "connection-2"));
        Assert.False(await store.AddConnectionAsync(classroomId, participantId, "Sam", "connection-2"));

        var participant = Assert.Single(await store.GetParticipantsAsync(classroomId));
        Assert.Equal(participantId, participant.UserId);
        Assert.Equal("Sam", participant.DisplayName);

        Assert.False(await store.RemoveConnectionAsync(classroomId, participantId, "connection-1"));
        Assert.False(await store.RemoveConnectionAsync(classroomId, participantId, "connection-1"));
        Assert.Single(await store.GetParticipantsAsync(classroomId));

        Assert.True(await store.RemoveConnectionAsync(classroomId, participantId, "connection-2"));
        Assert.Empty(await store.GetParticipantsAsync(classroomId));
    }

    [Fact]
    public async Task Presence_KeysExpireAndClearRemovesThem()
    {
        var store = new RedisClassroomPresenceStore(fixture.Redis);
        await store.AddConnectionAsync(classroomId, participantId, "Sam", "connection-1");

        await AssertExpiresAsync($"EducationPlatform:Presence:{classroomId:N}:participants");
        await AssertExpiresAsync($"EducationPlatform:Presence:{classroomId:N}:participant:{participantId:N}:connections");

        await store.ClearAsync(classroomId);

        Assert.Empty(await store.GetParticipantsAsync(classroomId));
        Assert.False(await Database.KeyExistsAsync($"EducationPlatform:Presence:{classroomId:N}:participant:{participantId:N}:connections"));
    }

    [Fact]
    public async Task HandRaises_KeepTheQueueInRaiseOrder()
    {
        var store = new RedisClassroomHandRaiseStore(fixture.Redis);
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var third = Guid.NewGuid();

        Assert.True(await store.RaiseHandAsync(classroomId, second, "Second", Now.AddSeconds(2)));
        Assert.True(await store.RaiseHandAsync(classroomId, first, "First", Now.AddSeconds(1)));
        Assert.True(await store.RaiseHandAsync(classroomId, third, "Third", Now.AddSeconds(3)));
        Assert.False(await store.RaiseHandAsync(classroomId, first, "First", Now.AddSeconds(9)));

        var hands = await store.GetRaisedHandsAsync(classroomId);
        Assert.Equal([first, second, third], hands.Select(hand => hand.UserId));
        Assert.Equal(Now.AddSeconds(1), hands.First().RaisedAt);
        Assert.Equal("First", hands.First().DisplayName);

        Assert.True(await store.LowerHandAsync(classroomId, second));
        Assert.False(await store.LowerHandAsync(classroomId, second));
        Assert.Equal([first, third], (await store.GetRaisedHandsAsync(classroomId)).Select(hand => hand.UserId));
    }

    [Fact]
    public async Task HandRaises_KeysExpireAndClearRemovesThem()
    {
        var store = new RedisClassroomHandRaiseStore(fixture.Redis);
        await store.RaiseHandAsync(classroomId, participantId, "Sam", Now);

        await AssertExpiresAsync($"EducationPlatform:HandRaises:{classroomId:N}:queue");
        await AssertExpiresAsync($"EducationPlatform:HandRaises:{classroomId:N}:display-names");

        await store.ClearAsync(classroomId);

        Assert.Empty(await store.GetRaisedHandsAsync(classroomId));
    }

    [Fact]
    public async Task Blocks_AreKeptPerClassroomUntilLiftedOrCleared()
    {
        var store = new RedisClassroomBlockStore(fixture.Redis);
        var otherClassroomId = Guid.NewGuid();

        await store.BlockAsync(classroomId, participantId);

        Assert.True(await store.IsBlockedAsync(classroomId, participantId));
        Assert.False(await store.IsBlockedAsync(otherClassroomId, participantId));
        await AssertExpiresAsync($"EducationPlatform:Blocks:{classroomId:N}");

        Assert.True(await store.UnblockAsync(classroomId, participantId));
        Assert.False(await store.UnblockAsync(classroomId, participantId));
        Assert.False(await store.IsBlockedAsync(classroomId, participantId));

        await store.BlockAsync(classroomId, participantId);
        await store.ClearAsync(classroomId);
        Assert.False(await store.IsBlockedAsync(classroomId, participantId));
    }

    [Fact]
    public async Task MediaGrants_AreKeptUntilRevokedOrCleared()
    {
        var store = new RedisClassroomMediaGrantStore(fixture.Redis);
        var otherId = Guid.NewGuid();

        Assert.True(await store.GrantAsync(classroomId, participantId));
        Assert.False(await store.GrantAsync(classroomId, participantId));
        Assert.True(await store.GrantAsync(classroomId, otherId));

        Assert.True(await store.IsGrantedAsync(classroomId, participantId));
        Assert.Equal(
            new[] { participantId, otherId }.OrderBy(id => id),
            (await store.GetGrantedAsync(classroomId)).OrderBy(id => id));
        await AssertExpiresAsync($"EducationPlatform:MediaGrants:{classroomId:N}");

        Assert.True(await store.RevokeAsync(classroomId, participantId));
        Assert.False(await store.RevokeAsync(classroomId, participantId));
        Assert.Equal([otherId], await store.GetGrantedAsync(classroomId));

        await store.ClearAsync(classroomId);
        Assert.Empty(await store.GetGrantedAsync(classroomId));
    }

    [Fact]
    public async Task EvictionChannel_ReachesASubscriberOnAnotherConnection()
    {
        // Like two API instances: the removal happens on one, the connection is held by the other.
        await using var otherInstance = await fixture.ConnectAsync();
        var received = new TaskCompletionSource<(Guid, Guid)>(TaskCreationOptions.RunContinuationsAsynchronously);
        await new RedisClassroomEvictionChannel(otherInstance).SubscribeAsync((classroom, participant) =>
        {
            if (classroom == classroomId)
            {
                received.TrySetResult((classroom, participant));
            }

            return Task.CompletedTask;
        });

        await new RedisClassroomEvictionChannel(fixture.Redis).PublishAsync(classroomId, participantId);

        Assert.Equal((classroomId, participantId), await received.Task.WaitAsync(TimeSpan.FromSeconds(10)));
    }

    private async Task AssertExpiresAsync(string key)
    {
        var timeToLive = await Database.KeyTimeToLiveAsync(key);

        Assert.NotNull(timeToLive);
        Assert.InRange(timeToLive.Value, TimeSpan.FromHours(23), TimeSpan.FromHours(24));
    }
}

using StackExchange.Redis;
using Testcontainers.Redis;

namespace EducationPlatform.IntegrationTests;

/// <summary>
/// One Redis container (the same image as compose.yaml) shared by every test in the
/// <see cref="RedisCollection"/>. Tests use fresh classroom IDs, so they don't see each other's keys.
/// </summary>
public sealed class RedisFixture : IAsyncLifetime
{
    private readonly RedisContainer container = new RedisBuilder("redis:8-alpine").Build();

    public IConnectionMultiplexer Redis { get; private set; } = null!;

    public string ConnectionString => container.GetConnectionString();

    public async Task InitializeAsync()
    {
        await container.StartAsync();
        Redis = await ConnectionMultiplexer.ConnectAsync(ConnectionString);
    }

    public async Task DisposeAsync()
    {
        await Redis.DisposeAsync();
        await container.DisposeAsync();
    }

    /// <summary>A second connection, as another API instance would have.</summary>
    public Task<ConnectionMultiplexer> ConnectAsync() => ConnectionMultiplexer.ConnectAsync(ConnectionString);
}

[CollectionDefinition(Name)]
public sealed class RedisCollection : ICollectionFixture<RedisFixture>
{
    public const string Name = "Redis";
}

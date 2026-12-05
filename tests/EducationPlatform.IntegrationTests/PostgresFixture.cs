using EducationPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;

namespace EducationPlatform.IntegrationTests;

/// <summary>
/// One PostgreSQL 17 container (with pgvector, the same image as compose.yaml) shared by every test
/// in the <see cref="PostgresCollection"/>. All EF migrations are applied once to a template
/// database; each test gets its own fresh copy through <see cref="CreateDatabaseAsync"/>.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private const string Image = "pgvector/pgvector:0.8.7-pg17-bookworm";
    private const string TemplateDatabase = "education_platform_template";

    private readonly PostgreSqlContainer container = new PostgreSqlBuilder(Image).Build();

    public async Task InitializeAsync()
    {
        await container.StartAsync();

        await ExecuteAsync($"CREATE DATABASE \"{TemplateDatabase}\"");

        await using (var context = CreateDbContext(ConnectionStringFor(TemplateDatabase)))
        {
            await context.Database.MigrateAsync();
        }

        // CREATE DATABASE ... TEMPLATE fails while anything is connected to the template.
        NpgsqlConnection.ClearAllPools();
    }

    public Task DisposeAsync() => container.DisposeAsync().AsTask();

    /// <summary>
    /// Creates an empty, fully migrated database for one test and returns its connection string.
    /// </summary>
    public async Task<string> CreateDatabaseAsync()
    {
        // Every test database keeps its own pool of idle connections; with one database per test they
        // add up past the server's max_connections. Tests in the collection run one at a time, so the
        // earlier tests' pools can be closed here.
        NpgsqlConnection.ClearAllPools();

        var name = $"test_{Guid.NewGuid():N}";
        await ExecuteAsync($"CREATE DATABASE \"{name}\" TEMPLATE \"{TemplateDatabase}\"");
        return ConnectionStringFor(name);
    }

    public static EducationPlatformDbContext CreateDbContext(string connectionString)
    {
        var options = new DbContextOptionsBuilder<EducationPlatformDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new EducationPlatformDbContext(options);
    }

    private string ConnectionStringFor(string database) =>
        new NpgsqlConnectionStringBuilder(container.GetConnectionString())
        {
            Database = database,
        }.ConnectionString;

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(container.GetConnectionString());
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}

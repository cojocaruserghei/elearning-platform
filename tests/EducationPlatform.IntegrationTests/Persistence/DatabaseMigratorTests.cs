using EducationPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace EducationPlatform.IntegrationTests.Persistence;

/// <summary>The API applies pending migrations on start, unless the setting turns it off.</summary>
[Collection(PostgresCollection.Name)]
public sealed class DatabaseMigratorTests(PostgresFixture fixture)
{
    private const string PreviousMigration = "20261206202451_AddClassroomMessageSharedMaterial";

    [Fact]
    public async Task MigrateAsync_AppliesPendingMigrations_AndThenHasNothingToDo()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        await using var context = PostgresFixture.CreateDbContext(connectionString);
        await context.GetService<IMigrator>().MigrateAsync(PreviousMigration);
        Assert.NotEmpty(await context.Database.GetPendingMigrationsAsync());

        var migrator = Create(context, enabled: null);
        await migrator.MigrateAsync();

        Assert.Empty(await context.Database.GetPendingMigrationsAsync());

        // A second start finds the schema up to date.
        await migrator.MigrateAsync();
        Assert.Empty(await context.Database.GetPendingMigrationsAsync());
    }

    [Fact]
    public async Task MigrateAsync_DoesNothing_WhenTurnedOff()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        await using var context = PostgresFixture.CreateDbContext(connectionString);
        await context.GetService<IMigrator>().MigrateAsync(PreviousMigration);

        await Create(context, enabled: "false").MigrateAsync();

        Assert.NotEmpty(await context.Database.GetPendingMigrationsAsync());
    }

    private static DatabaseMigrator Create(EducationPlatformDbContext context, string? enabled)
    {
        var settings = new Dictionary<string, string?>();

        if (enabled is not null)
        {
            settings[DatabaseMigrator.EnabledSetting] = enabled;
        }

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        return new DatabaseMigrator(context, configuration, NullLogger<DatabaseMigrator>.Instance);
    }
}

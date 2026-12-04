using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.IntegrationTests;

[Collection(PostgresCollection.Name)]
public sealed class PostgresFixtureTests(PostgresFixture fixture)
{
    [Fact]
    public async Task CreateDatabaseAsync_ReturnsDatabaseWithAllMigrationsApplied()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        await using var context = PostgresFixture.CreateDbContext(connectionString);

        var pending = await context.Database.GetPendingMigrationsAsync();
        var applied = await context.Database.GetAppliedMigrationsAsync();

        Assert.Empty(pending);
        Assert.NotEmpty(applied);
    }

    [Fact]
    public async Task CreateDatabaseAsync_GivesEachCallACleanSeparateDatabase()
    {
        var first = await fixture.CreateDatabaseAsync();
        var second = await fixture.CreateDatabaseAsync();

        Assert.NotEqual(first, second);

        await using var context = PostgresFixture.CreateDbContext(second);
        Assert.Equal(0, await context.Courses.CountAsync());
    }
}

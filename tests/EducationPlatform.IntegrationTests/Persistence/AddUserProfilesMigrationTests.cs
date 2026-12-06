using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace EducationPlatform.IntegrationTests.Persistence;

/// <summary>Spec 014 research R9: existing users get the migration time, and the default goes again.</summary>
[Collection(PostgresCollection.Name)]
public sealed class AddUserProfilesMigrationTests(PostgresFixture fixture)
{
    private const string PreviousMigration = "20261206081204_AddSessionRecordings";

    [Fact]
    public async Task ExistingUsers_GetTheMigrationTime_AndNullProfileColumns()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var userId = Guid.NewGuid();

        await using (var context = PostgresFixture.CreateDbContext(connectionString))
        {
            var migrator = context.GetService<IMigrator>();
            await migrator.MigrateAsync(PreviousMigration);
            await context.Database.ExecuteSqlAsync($"""
                INSERT INTO "AspNetUsers" ("Id", "UserName", "Email", "DisplayName", "IsActive", "EmailConfirmed",
                    "PhoneNumberConfirmed", "TwoFactorEnabled", "LockoutEnabled", "AccessFailedCount")
                VALUES ({userId}, 'old@example.test', 'old@example.test', 'Old', true, true, false, false, true, 0)
                """);

            var before = DateTimeOffset.UtcNow.AddMinutes(-1);
            await migrator.MigrateAsync();

            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand(
                """
                SELECT "CreatedAt", "Bio", "PreferredLanguage", "AvatarKey", "PendingAvatarKey", "AvatarScanStatus",
                    (SELECT column_default FROM information_schema.columns
                     WHERE table_name = 'AspNetUsers' AND column_name = 'CreatedAt')
                FROM "AspNetUsers" WHERE "Id" = @id
                """,
                connection);
            command.Parameters.AddWithValue("id", userId);
            await using var reader = await command.ExecuteReaderAsync();
            Assert.True(await reader.ReadAsync());

            Assert.True(reader.GetFieldValue<DateTimeOffset>(0) >= before);
            for (var column = 1; column <= 6; column++)
            {
                Assert.True(reader.IsDBNull(column), $"column {column} should be null");
            }
        }

    }
}

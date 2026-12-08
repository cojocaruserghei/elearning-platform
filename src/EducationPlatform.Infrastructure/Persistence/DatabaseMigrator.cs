using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace EducationPlatform.Infrastructure.Persistence;

/// <summary>
/// Applies pending EF Core migrations when the API starts, so a fresh pull never runs against an old schema.
/// Set <c>Database:ApplyMigrationsOnStartup</c> to <c>false</c> to apply them some other way, for example from
/// a deployment step. EF Core takes a database lock while migrating, so two instances starting together are safe.
/// </summary>
public sealed partial class DatabaseMigrator(
    EducationPlatformDbContext dbContext,
    IConfiguration configuration,
    ILogger<DatabaseMigrator> logger)
{
    public const string EnabledSetting = "Database:ApplyMigrationsOnStartup";

    public async Task MigrateAsync(CancellationToken cancellationToken = default)
    {
        if (!configuration.GetValue(EnabledSetting, defaultValue: true))
        {
            LogSkipped(logger, EnabledSetting);
            return;
        }

        var pending = (await dbContext.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();

        if (pending.Count == 0)
        {
            LogUpToDate(logger);
            return;
        }

        LogApplying(logger, pending.Count, string.Join(", ", pending));
        await dbContext.Database.MigrateAsync(cancellationToken);
        LogApplied(logger, pending.Count);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Skipping database migrations: {Setting} is false.")]
    private static partial void LogSkipped(ILogger logger, string setting);

    [LoggerMessage(Level = LogLevel.Information, Message = "The database schema is up to date.")]
    private static partial void LogUpToDate(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Applying {Count} database migration(s): {Migrations}.")]
    private static partial void LogApplying(ILogger logger, int count, string migrations);

    [LoggerMessage(Level = LogLevel.Information, Message = "Applied {Count} database migration(s).")]
    private static partial void LogApplied(ILogger logger, int count);
}

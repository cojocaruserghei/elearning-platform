using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.Notifications.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EducationPlatform.Infrastructure.Notifications;

/// <summary>
/// Deletes notifications older than <c>Notifications:Retention</c> (FR-009, research R13), oldest first,
/// <see cref="BatchSize"/> rows per statement so no statement holds locks for long.
/// </summary>
public sealed class CleanupNotifications(
    INotificationRepository notifications,
    TimeProvider timeProvider,
    IOptions<NotificationSettings> options,
    ILogger<CleanupNotifications> logger) : IRecurringJob
{
    public const string RecurringJobId = "notifications.cleanup";
    public const string Cron = "15 4 * * *";
    public const int BatchSize = 5000;

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var retention = options.Value.Retention;
        var cutoff = timeProvider.GetUtcNow() - retention;
        var total = 0;

        int deleted;
        do
        {
            deleted = await notifications.DeleteCreatedBeforeAsync(cutoff, BatchSize, cancellationToken);
            total += deleted;
        }
        while (deleted == BatchSize);

        logger.LogInformation("Deleted {DeletedCount} notifications older than {Retention}.", total, retention);
    }
}

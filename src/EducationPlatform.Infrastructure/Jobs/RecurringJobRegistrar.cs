using Hangfire;
using Hangfire.Common;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EducationPlatform.Infrastructure.Jobs;

/// <summary>
/// At startup, adds or updates every registered recurring job in Hangfire (UTC, relaxed misfire
/// handling) and removes stored recurring jobs that are no longer registered (research R6).
/// </summary>
public sealed class RecurringJobRegistrar(
    IRecurringJobManager recurringJobManager,
    JobStorage storage,
    JobRegistry registry,
    IOptions<JobsOptions> options,
    ILogger<RecurringJobRegistrar> logger) : IHostedService
{
    /// <summary>The set in which Hangfire keeps the IDs of all recurring jobs.</summary>
    public const string RecurringJobsSetKey = "recurring-jobs";

    private static readonly RecurringJobOptions JobOptions = new()
    {
        TimeZone = TimeZoneInfo.Utc,
        MisfireHandling = MisfireHandlingMode.Relaxed,
    };

    public Task StartAsync(CancellationToken cancellationToken)
    {
        var definitions = registry.ResolveRecurringJobs(options.Value.Recurring);

        foreach (var definition in definitions)
        {
            recurringJobManager.AddOrUpdate(definition.Id, CreateJob(definition.JobType), definition.Cron, JobOptions);
            logger.LogInformation(
                "Recurring job {RecurringJobId} registered with cron {Cron} (UTC).",
                definition.Id,
                definition.Cron);
        }

        var registeredIds = definitions.Select(definition => definition.Id).ToHashSet(StringComparer.Ordinal);

        using var connection = storage.GetConnection();
        foreach (var storedId in connection.GetAllItemsFromSet(RecurringJobsSetKey))
        {
            if (!registeredIds.Contains(storedId))
            {
                recurringJobManager.RemoveIfExists(storedId);
                logger.LogInformation("Recurring job {RecurringJobId} is no longer registered and was removed.", storedId);
            }
        }

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>
    /// The same job as <c>Job.FromExpression&lt;RecurringJobDispatcher&lt;T&gt;&gt;(d =&gt; d.RunAsync(CancellationToken.None))</c>,
    /// built for a job type known only at run time.
    /// </summary>
    internal static Job CreateJob(Type recurringJobType)
    {
        var dispatcherType = typeof(RecurringJobDispatcher<>).MakeGenericType(recurringJobType);
        var method = dispatcherType.GetMethod(nameof(RecurringJobDispatcher<CleanupFailedJobs>.RunAsync))!;
        return new Job(dispatcherType, method, CancellationToken.None);
    }
}

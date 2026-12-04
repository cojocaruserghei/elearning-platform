using EducationPlatform.Application.Common.Jobs;
using Hangfire;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EducationPlatform.Infrastructure.Jobs;

/// <summary>
/// Hangfire never expires Failed jobs, so this deletes those that failed more than
/// <c>Jobs:FailedRetention</c> ago. Deleted jobs then expire like Succeeded ones (research R8, FR-008).
/// </summary>
public sealed class CleanupFailedJobs(
    JobStorage storage,
    IBackgroundJobClient client,
    TimeProvider timeProvider,
    IOptions<JobsOptions> options,
    ILogger<CleanupFailedJobs> logger) : IRecurringJob
{
    public const string RecurringJobId = "jobs.cleanup-failed";
    public const string Cron = "0 3 * * *";

    public const int PageSize = 500;

    public Task RunAsync(CancellationToken cancellationToken)
    {
        var cutoff = timeProvider.GetUtcNow().UtcDateTime - options.Value.FailedRetention;
        var monitoring = storage.GetMonitoringApi();
        var deleted = 0;

        // A deleted job leaves the Failed list, so the offset only moves past jobs that stay.
        var offset = 0;
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var page = monitoring.FailedJobs(offset, PageSize);
            foreach (var (jobId, failedJob) in page)
            {
                if (failedJob?.FailedAt is { } failedAt && failedAt < cutoff && client.Delete(jobId))
                {
                    deleted++;
                }
                else
                {
                    offset++;
                }
            }

            if (page.Count < PageSize)
            {
                break;
            }
        }

        logger.LogInformation(
            "Deleted {DeletedCount} failed jobs older than {FailedRetention}.",
            deleted,
            options.Value.FailedRetention);

        return Task.CompletedTask;
    }
}

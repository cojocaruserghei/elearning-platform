using EducationPlatform.Application.Common.Jobs;
using Hangfire;
using Hangfire.Server;
using Microsoft.Extensions.Logging;

namespace EducationPlatform.Infrastructure.Jobs;

/// <summary>
/// Scoped <see cref="IJobScheduler"/>. Buffers jobs; <see cref="PendingJobsInterceptor"/> calls
/// <see cref="HandOver"/> after the save or transaction commits and <see cref="Discard"/> when it
/// fails (research R3).
/// </summary>
public sealed class HangfireJobScheduler(
    IBackgroundJobClient backgroundJobClient,
    JobRegistry registry,
    ILogger<HangfireJobScheduler> logger)
    : IJobScheduler
{
    private readonly List<PendingJob> pendingJobs = [];

    public int PendingCount => pendingJobs.Count;

    public void Enqueue<TJob>(TJob job)
        where TJob : IJob
    {
        EnsureRegistered(job);

        pendingJobs.Add(new PendingJob(
            typeof(TJob),
            client => client.Enqueue<JobDispatcher<TJob>>(
                dispatcher => dispatcher.RunAsync(job, (PerformContext?)null, CancellationToken.None))));
    }

    public void Schedule<TJob>(TJob job, DateTimeOffset runAt)
        where TJob : IJob
    {
        EnsureRegistered(job);

        pendingJobs.Add(new PendingJob(
            typeof(TJob),
            client => client.Schedule<JobDispatcher<TJob>>(
                dispatcher => dispatcher.RunAsync(job, (PerformContext?)null, CancellationToken.None),
                runAt)));
    }

    /// <summary>
    /// Hands every buffered job to Hangfire. The business change is already committed, so a failure
    /// here is logged, not thrown; work that must not be lost uses an outbox (research R3).
    /// </summary>
    public void HandOver()
    {
        if (pendingJobs.Count == 0)
        {
            return;
        }

        var jobs = pendingJobs.ToList();
        pendingJobs.Clear();

        foreach (var job in jobs)
        {
            try
            {
                job.HandOver(backgroundJobClient);
            }
            catch (Exception exception)
            {
                logger.LogError(
                    exception,
                    "Job {JobType} could not be handed to Hangfire after commit and is lost.",
                    job.JobType.Name);
            }
        }
    }

    public void Discard() => pendingJobs.Clear();

    private void EnsureRegistered<TJob>(TJob job)
        where TJob : IJob
    {
        ArgumentNullException.ThrowIfNull(job);

        if (!registry.IsRegistered(typeof(TJob)))
        {
            throw new InvalidOperationException(
                $"Job type {typeof(TJob).Name} is not registered. Call AddJob<{typeof(TJob).Name}, THandler>() in DependencyInjection.");
        }
    }
}

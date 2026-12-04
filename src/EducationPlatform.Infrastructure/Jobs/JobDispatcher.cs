using System.Diagnostics;
using EducationPlatform.Application.Common.Jobs;
using Hangfire.Server;
using Microsoft.Extensions.Logging;

namespace EducationPlatform.Infrastructure.Jobs;

/// <summary>
/// Hangfire's entry point for one-off jobs. Hangfire creates it in a new DI scope per run, so the
/// handler gets its own DbContext. Traces and counts each run, logs failures without the payload,
/// and rethrows so Hangfire can retry.
/// </summary>
public sealed class JobDispatcher<TJob>(
    IJobHandler<TJob> handler,
    ILogger<JobDispatcher<TJob>> logger)
    where TJob : IJob
{
    private static readonly string JobType = typeof(TJob).Name;

    /// <param name="job">The payload.</param>
    /// <param name="context">Filled in by Hangfire when the job runs; pass <c>null</c> when enqueueing.</param>
    /// <param name="cancellationToken">Hangfire's shutdown token; pass <c>CancellationToken.None</c> when enqueueing.</param>
    public async Task RunAsync(TJob job, PerformContext? context, CancellationToken cancellationToken)
    {
        var jobId = context?.BackgroundJob?.Id;
        var attempt = (context?.GetJobParameter<int>("RetryCount") ?? 0) + 1;

        using var activity = JobsTelemetry.ActivitySource.StartActivity(JobsTelemetry.RunActivityName);
        activity?.SetTag(JobsTelemetry.JobTypeTag, JobType);
        activity?.SetTag(JobsTelemetry.JobIdTag, jobId);
        activity?.SetTag(JobsTelemetry.JobAttemptTag, attempt);

        try
        {
            await handler.HandleAsync(job, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Shutdown: Hangfire puts the job back in the queue; this is not a failure.
            activity?.SetTag(JobsTelemetry.JobOutcomeTag, JobsTelemetry.OutcomeCancelled);
            logger.LogInformation(
                "Job {JobType} {JobId} was cancelled by shutdown on attempt {Attempt}.",
                JobType,
                jobId,
                attempt);
            throw;
        }
        catch (Exception exception)
        {
            activity?.SetTag(JobsTelemetry.JobOutcomeTag, JobsTelemetry.OutcomeFailed);
            activity?.SetStatus(ActivityStatusCode.Error, exception.GetType().Name);
            JobsTelemetry.RecordFailed(JobType);
            logger.LogError(
                exception,
                "Job {JobType} {JobId} failed on attempt {Attempt}.",
                JobType,
                jobId,
                attempt);
            throw;
        }

        activity?.SetTag(JobsTelemetry.JobOutcomeTag, JobsTelemetry.OutcomeSucceeded);
        JobsTelemetry.RecordSucceeded(JobType);
    }
}

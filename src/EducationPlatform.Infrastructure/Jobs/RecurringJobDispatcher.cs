using System.Diagnostics;
using EducationPlatform.Application.Common.Jobs;
using Hangfire;
using Microsoft.Extensions.Logging;

namespace EducationPlatform.Infrastructure.Jobs;

/// <summary>
/// Hangfire's entry point for recurring jobs. Never overlaps itself; retries come only from
/// <see cref="JobRetryFilter"/>, which gives recurring jobs none (research R5, R6).
/// </summary>
public sealed class RecurringJobDispatcher<T>(
    T recurringJob,
    ILogger<RecurringJobDispatcher<T>> logger)
    where T : IRecurringJob
{
    private static readonly string JobType = typeof(T).Name;

    [DisableConcurrentExecution(timeoutInSeconds: 60)]
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        using var activity = JobsTelemetry.ActivitySource.StartActivity(JobsTelemetry.RunActivityName);
        activity?.SetTag(JobsTelemetry.JobTypeTag, JobType);

        try
        {
            await recurringJob.RunAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            activity?.SetTag(JobsTelemetry.JobOutcomeTag, JobsTelemetry.OutcomeCancelled);
            logger.LogInformation("Recurring job {JobType} was cancelled by shutdown.", JobType);
            throw;
        }
        catch (Exception exception)
        {
            activity?.SetTag(JobsTelemetry.JobOutcomeTag, JobsTelemetry.OutcomeFailed);
            activity?.SetStatus(ActivityStatusCode.Error, exception.GetType().Name);
            JobsTelemetry.RecordFailed(JobType);
            logger.LogError(exception, "Recurring job {JobType} failed.", JobType);
            throw;
        }

        activity?.SetTag(JobsTelemetry.JobOutcomeTag, JobsTelemetry.OutcomeSucceeded);
        JobsTelemetry.RecordSucceeded(JobType);
    }
}

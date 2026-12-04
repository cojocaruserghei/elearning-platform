using System.Collections.Concurrent;
using Hangfire;
using Hangfire.Common;
using Hangfire.States;
using Hangfire.Storage;

namespace EducationPlatform.Infrastructure.Jobs;

/// <summary>
/// The only retry filter (research R5). It replaces Hangfire's global
/// <see cref="AutomaticRetryAttribute"/> and delegates to one configured per policy:
/// one-off jobs get the attempt limit registered with <c>AddJob</c> (or <c>DefaultMaxAttempts</c>)
/// with Hangfire's growing delay; recurring jobs get no retry and are deleted on failure.
/// </summary>
public sealed class JobRetryFilter(JobRegistry registry, int defaultMaxAttempts)
    : JobFilterAttribute, IElectStateFilter, IApplyStateFilter
{
    private readonly ConcurrentDictionary<JobRetryPolicy, AutomaticRetryAttribute> retryFilters = new();

    public void OnStateElection(ElectStateContext context) =>
        GetRetryFilter(context.BackgroundJob.Job).OnStateElection(context);

    public void OnStateApplied(ApplyStateContext context, IWriteOnlyTransaction transaction) =>
        GetRetryFilter(context.BackgroundJob.Job).OnStateApplied(context, transaction);

    public void OnStateUnapplied(ApplyStateContext context, IWriteOnlyTransaction transaction) =>
        GetRetryFilter(context.BackgroundJob.Job).OnStateUnapplied(context, transaction);

    /// <summary>
    /// Retries after the first attempt and what happens when they run out, for the job's type.
    /// </summary>
    public JobRetryPolicy GetPolicy(Job? job)
    {
        var type = job?.Type;

        if (type is { IsGenericType: true })
        {
            var definition = type.GetGenericTypeDefinition();

            if (definition == typeof(RecurringJobDispatcher<>))
            {
                return new JobRetryPolicy(Retries: 0, AttemptsExceededAction.Delete);
            }

            if (definition == typeof(JobDispatcher<>))
            {
                var maxAttempts = registry.GetMaxAttempts(type.GetGenericArguments()[0], defaultMaxAttempts);
                return new JobRetryPolicy(Retries: maxAttempts - 1, AttemptsExceededAction.Fail);
            }
        }

        return new JobRetryPolicy(Retries: defaultMaxAttempts - 1, AttemptsExceededAction.Fail);
    }

    private AutomaticRetryAttribute GetRetryFilter(Job? job) =>
        retryFilters.GetOrAdd(
            GetPolicy(job),
            policy => new AutomaticRetryAttribute
            {
                Attempts = policy.Retries,
                OnAttemptsExceeded = policy.OnAttemptsExceeded,
            });
}

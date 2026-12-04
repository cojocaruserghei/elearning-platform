using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Infrastructure.Jobs;
using Hangfire;
using Hangfire.Common;

namespace EducationPlatform.UnitTests.Infrastructure.Jobs;

public sealed class JobRetryFilterTests
{
    private const int DefaultMaxAttempts = 5;

    [Fact]
    public void GetPolicy_OneOffJobWithLimit_RetriesLimitMinusOneThenFails()
    {
        var registry = new JobRegistry();
        registry.AddJob(typeof(LimitedJob), maxAttempts: 3);
        var filter = new JobRetryFilter(registry, DefaultMaxAttempts);

        var policy = filter.GetPolicy(DispatcherJob(new LimitedJob(Guid.NewGuid())));

        Assert.Equal(new JobRetryPolicy(2, AttemptsExceededAction.Fail), policy);
    }

    [Fact]
    public void GetPolicy_OneOffJobWithoutLimit_UsesDefaultMaxAttempts()
    {
        var registry = new JobRegistry();
        registry.AddJob(typeof(UnlimitedJob), maxAttempts: null);
        var filter = new JobRetryFilter(registry, DefaultMaxAttempts);

        var policy = filter.GetPolicy(DispatcherJob(new UnlimitedJob(Guid.NewGuid())));

        Assert.Equal(new JobRetryPolicy(DefaultMaxAttempts - 1, AttemptsExceededAction.Fail), policy);
    }

    [Fact]
    public void GetPolicy_OneAttempt_NoRetry()
    {
        var registry = new JobRegistry();
        registry.AddJob(typeof(LimitedJob), maxAttempts: 1);
        var filter = new JobRetryFilter(registry, DefaultMaxAttempts);

        var policy = filter.GetPolicy(DispatcherJob(new LimitedJob(Guid.NewGuid())));

        Assert.Equal(0, policy.Retries);
    }

    [Fact]
    public void GetPolicy_RecurringJob_NoRetryAndDeleteOnFailure()
    {
        var filter = new JobRetryFilter(new JobRegistry(), DefaultMaxAttempts);
        var job = Job.FromExpression<RecurringJobDispatcher<TestRecurringJob>>(
            dispatcher => dispatcher.RunAsync(CancellationToken.None));

        var policy = filter.GetPolicy(job);

        Assert.Equal(new JobRetryPolicy(0, AttemptsExceededAction.Delete), policy);
    }

    [Fact]
    public void GetPolicy_UnknownJobOrNull_UsesDefault()
    {
        var filter = new JobRetryFilter(new JobRegistry(), DefaultMaxAttempts);
        var otherJob = Job.FromExpression<OtherWork>(work => work.Run());

        Assert.Equal(new JobRetryPolicy(DefaultMaxAttempts - 1, AttemptsExceededAction.Fail), filter.GetPolicy(otherJob));
        Assert.Equal(new JobRetryPolicy(DefaultMaxAttempts - 1, AttemptsExceededAction.Fail), filter.GetPolicy(null));
    }

    [Fact]
    public void UseRetryFilter_ReplacesGlobalAutomaticRetryAndEarlierFilters()
    {
        var first = new JobRetryFilter(new JobRegistry(), DefaultMaxAttempts);
        var second = new JobRetryFilter(new JobRegistry(), DefaultMaxAttempts);

        JobsServiceCollectionExtensions.UseRetryFilter(first);
        JobsServiceCollectionExtensions.UseRetryFilter(second);

        var instances = GlobalJobFilters.Filters.Select(filter => filter.Instance).ToList();
        Assert.DoesNotContain(instances, instance => instance is AutomaticRetryAttribute);
        Assert.Same(second, Assert.Single(instances.OfType<JobRetryFilter>()));
    }

    [Fact]
    public void RecurringJobDispatcher_HasNoRetryAttribute()
    {
        var method = typeof(RecurringJobDispatcher<TestRecurringJob>).GetMethod(nameof(RecurringJobDispatcher<TestRecurringJob>.RunAsync))!;

        Assert.Empty(method.GetCustomAttributes(typeof(AutomaticRetryAttribute), inherit: true));
        Assert.Empty(typeof(RecurringJobDispatcher<TestRecurringJob>).GetCustomAttributes(typeof(AutomaticRetryAttribute), inherit: true));
    }

    private static Job DispatcherJob<TJob>(TJob job)
        where TJob : IJob =>
        Job.FromExpression<JobDispatcher<TJob>>(
            dispatcher => dispatcher.RunAsync(job, null, CancellationToken.None));

    public sealed record LimitedJob(Guid Id) : IJob;

    public sealed record UnlimitedJob(Guid Id) : IJob;

    public sealed class TestRecurringJob : IRecurringJob
    {
        public Task RunAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    public sealed class OtherWork
    {
        public void Run()
        {
        }
    }
}

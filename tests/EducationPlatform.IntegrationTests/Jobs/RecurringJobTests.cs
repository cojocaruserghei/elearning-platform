using EducationPlatform.Infrastructure.Jobs;
using Hangfire;
using Hangfire.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace EducationPlatform.IntegrationTests.Jobs;

/// <summary>
/// Recurring jobs on two Hangfire servers sharing one database. The cron never fires during a test
/// (1 January only); each test rewrites the job's stored run times so occurrences are already missed, so
/// the tests don't wait for a minute boundary.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class RecurringJobTests(PostgresFixture fixture)
{
    private const string JobId = "tests.counting";
    private const string OtherJobId = "tests.other-counting";
    private const string YearlyCron = "0 0 1 1 *";

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan Settle = TimeSpan.FromSeconds(4);

    [Fact]
    public async Task DueOccurrence_TwoServers_RunsOnce()
    {
        var runs = CountingRecurringJob.Runs = new RecurringRuns(TimeSpan.Zero);
        using var host = await StartHostAsync();
        // One occurrence (1 January this year) has passed since the job was last run.
        MissOccurrencesSince(host.Storage, new DateTime(DateTime.UtcNow.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMinutes(-1));

        host.StartServer("first");
        host.StartServer("second");

        Assert.True(await Eventually.HoldsAsync(() => runs.Count > 0, Timeout));
        await Task.Delay(Settle);
        Assert.Equal(1, runs.Count);
    }

    [Fact]
    public async Task SlowJob_TriggeredTwice_RunsDoNotOverlap()
    {
        var runs = CountingRecurringJob.Runs = new RecurringRuns(TimeSpan.FromSeconds(3));
        using var host = await StartHostAsync();
        host.StartServer("first");
        host.StartServer("second");
        var manager = host.Services.GetRequiredService<IRecurringJobManager>();

        manager.Trigger(JobId);
        manager.Trigger(JobId);

        Assert.True(await Eventually.HoldsAsync(() => runs.Count == 2, Timeout));
        Assert.Equal(1, runs.MaxRunning);
    }

    [Fact]
    public async Task TwoDifferentSlowJobs_TriggeredTogether_RunAtTheSameTime()
    {
        var runs = CountingRecurringJob.Runs = new RecurringRuns(TimeSpan.FromSeconds(3));
        using var host = await StartHostAsync(
            services => services.AddRecurringJob<OtherCountingRecurringJob>(OtherJobId, YearlyCron));
        host.StartServer("first");
        host.StartServer("second");
        var manager = host.Services.GetRequiredService<IRecurringJobManager>();

        manager.Trigger(JobId);
        manager.Trigger(OtherJobId);

        Assert.True(await Eventually.HoldsAsync(() => runs.Count == 2, Timeout));
        Assert.Equal(2, runs.MaxRunning);
    }

    [Fact]
    public async Task OccurrencesMissedWhileNoServerRan_RunOnceAtStart()
    {
        var runs = CountingRecurringJob.Runs = new RecurringRuns(TimeSpan.Zero);
        using var host = await StartHostAsync();
        // Three yearly occurrences passed while no server ran.
        MissOccurrencesSince(host.Storage, DateTime.UtcNow.AddYears(-3));

        host.StartServer("after-downtime");

        Assert.True(await Eventually.HoldsAsync(() => runs.Count > 0, Timeout));
        await Task.Delay(Settle);
        Assert.Equal(1, runs.Count);
    }

    private async Task<JobsTestHost> StartHostAsync(Action<IServiceCollection>? configure = null)
    {
        var host = new JobsTestHost(
            await fixture.CreateDatabaseAsync(),
            services =>
            {
                services.AddRecurringJob<CountingRecurringJob>(JobId, YearlyCron);
                configure?.Invoke(services);
            });

        foreach (var hostedService in host.Services.GetServices<IHostedService>().OfType<RecurringJobRegistrar>())
        {
            await hostedService.StartAsync(CancellationToken.None);
        }

        return host;
    }

    /// <summary>
    /// Rewrites the stored state of <see cref="JobId"/> as if it was created and last run at
    /// <paramref name="since"/> and no server has run since: Hangfire counts missed occurrences from
    /// <c>LastExecution</c> and picks the job up by its <c>NextExecution</c> score.
    /// </summary>
    private static void MissOccurrencesSince(JobStorage storage, DateTime since)
    {
        using var connection = storage.GetConnection();
        using var transaction = connection.CreateWriteTransaction();
        transaction.SetRangeInHash(
            $"recurring-job:{JobId}",
            [
                new KeyValuePair<string, string>("CreatedAt", JobHelper.SerializeDateTime(since)),
                new KeyValuePair<string, string>("LastExecution", JobHelper.SerializeDateTime(since)),
                new KeyValuePair<string, string>("NextExecution", JobHelper.SerializeDateTime(since)),
            ]);
        transaction.AddToSet(RecurringJobRegistrar.RecurringJobsSetKey, JobId, JobHelper.ToTimestamp(since));
        transaction.Commit();
    }
}

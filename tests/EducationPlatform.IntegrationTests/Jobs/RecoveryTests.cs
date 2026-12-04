using System.Diagnostics;
using EducationPlatform.Infrastructure.Jobs;
using Hangfire;
using Hangfire.States;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace EducationPlatform.IntegrationTests.Jobs;

/// <summary>
/// Recovery of running jobs (spec US3-2, US3-3). The invisibility timeout is a few seconds here, so the
/// options validator (minimum 1 minute in configuration) is removed for these tests only.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class RecoveryTests(PostgresFixture fixture)
{
    private static readonly TimeSpan InvisibilityTimeout = TimeSpan.FromSeconds(8);
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(40);

    [Fact]
    public async Task ServerDiesWhileJobRuns_SecondServerRunsItAfterInvisibilityTimeout()
    {
        var job = new RecoveryJob(Guid.NewGuid(), IgnoresCancellation: true);
        using var host = await CreateHostAsync();
        var hangfireJobId = Enqueue(host, job);

        var crashed = host.StartServer("crashes");
        Assert.True(await Eventually.HoldsAsync(() => RecoveryRuns.AttemptsFor(job.Id) == 1, Timeout));
        var firstAttemptAt = Stopwatch.StartNew();

        try
        {
            // The handler ignores the token, so its worker never returns the job: as if the process died.
            await StopAsync(crashed);
            host.StartServer("survivor");

            Assert.True(await Eventually.HoldsAsync(() => RecoveryRuns.CompletionsFor(job.Id) == 1, Timeout));
            Assert.True(
                firstAttemptAt.Elapsed >= InvisibilityTimeout - TimeSpan.FromSeconds(2),
                $"The job ran again after {firstAttemptAt.Elapsed}, before the invisibility timeout.");
            Assert.Equal(2, RecoveryRuns.AttemptsFor(job.Id));
            Assert.True(await Eventually.HoldsAsync(() => StateOf(host, hangfireJobId) == SucceededState.StateName, Timeout));
        }
        finally
        {
            RecoveryRuns.Release(job.Id);
        }
    }

    [Fact]
    public async Task NormalShutdownWhileJobRuns_TokenCancelledWithinShutdownTimeoutAndJobRunsAgainLater()
    {
        var job = new RecoveryJob(Guid.NewGuid(), IgnoresCancellation: false);
        using var host = await CreateHostAsync();
        var hangfireJobId = Enqueue(host, job);

        var stopping = host.StartServer("stopping");
        Assert.True(await Eventually.HoldsAsync(() => RecoveryRuns.AttemptsFor(job.Id) == 1, Timeout));
        var firstAttemptAt = Stopwatch.StartNew();

        var shutdown = Stopwatch.StartNew();
        await StopAsync(stopping);
        shutdown.Stop();

        Assert.NotNull(RecoveryRuns.CancelledAtFor(job.Id));
        Assert.True(
            shutdown.Elapsed < JobsTestHost.ShutdownTimeout,
            $"Shutdown took {shutdown.Elapsed}; the handler should stop within {JobsTestHost.ShutdownTimeout}.");
        // Hangfire returns the job to the queue and leaves its state as Processing until a worker takes it.
        Assert.Equal(ProcessingState.StateName, StateOf(host, hangfireJobId));

        host.StartServer("next");

        Assert.True(await Eventually.HoldsAsync(() => RecoveryRuns.CompletionsFor(job.Id) == 1, Timeout));
        // Requeued at shutdown, so it doesn't wait for the invisibility timeout like a crashed run.
        Assert.True(
            firstAttemptAt.Elapsed < InvisibilityTimeout,
            $"The job ran again after {firstAttemptAt.Elapsed}; it was not requeued at shutdown.");
        Assert.True(await Eventually.HoldsAsync(() => StateOf(host, hangfireJobId) == SucceededState.StateName, Timeout));
        Assert.Equal(2, RecoveryRuns.AttemptsFor(job.Id));
        // The cancelled run is not a failed attempt.
        using var connection = host.Storage.GetConnection();
        Assert.Null(connection.GetJobParameter(hangfireJobId, "RetryCount"));
    }

    private async Task<JobsTestHost> CreateHostAsync() =>
        new(
            await fixture.CreateDatabaseAsync(),
            services =>
            {
                services.RemoveAll<IValidateOptions<JobsOptions>>();
                services.AddJob<RecoveryJob, RecoveryJobHandler>();
            },
            new Dictionary<string, string?> { ["Jobs:InvisibilityTimeout"] = InvisibilityTimeout.ToString() });

    private static string Enqueue(JobsTestHost host, RecoveryJob job) =>
        host.Services.GetRequiredService<IBackgroundJobClient>()
            .Enqueue<JobDispatcher<RecoveryJob>>(dispatcher => dispatcher.RunAsync(job, null, CancellationToken.None));

    private static string? StateOf(JobsTestHost host, string hangfireJobId)
    {
        using var connection = host.Storage.GetConnection();
        return connection.GetJobData(hangfireJobId)?.State;
    }

    /// <summary>Stops a server, waiting at most a little longer than its shutdown timeout.</summary>
    private static async Task StopAsync(BackgroundJobServer server)
    {
        var stop = Task.Run(server.Dispose);
        await Task.WhenAny(stop, Task.Delay(JobsTestHost.ShutdownTimeout + TimeSpan.FromSeconds(5)));
    }
}

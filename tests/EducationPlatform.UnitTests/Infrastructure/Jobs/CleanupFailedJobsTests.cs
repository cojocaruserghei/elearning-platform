using EducationPlatform.Infrastructure.Jobs;
using Hangfire;
using Hangfire.States;
using Hangfire.Storage;
using Hangfire.Storage.Monitoring;
using Microsoft.Extensions.Options;
using Moq;

namespace EducationPlatform.UnitTests.Infrastructure.Jobs;

public sealed class CleanupFailedJobsTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 3, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Retention = TimeSpan.FromDays(30);

    [Fact]
    public async Task RunAsync_DeletesOnlyJobsFailedBeforeRetention()
    {
        var failed = new FakeFailedJobs();
        failed.Add("old", Now - Retention - TimeSpan.FromMinutes(1));
        failed.Add("new", Now - Retention + TimeSpan.FromMinutes(1));
        failed.Add("unknown", failedAt: null);

        await CreateCleanup(failed).RunAsync(CancellationToken.None);

        Assert.Equal(["old"], failed.DeletedIds);
        Assert.Equal(["new", "unknown"], failed.RemainingIds);
    }

    [Fact]
    public async Task RunAsync_MoreThanOnePage_DeletesAllOldAndKeepsAllNew()
    {
        var failed = new FakeFailedJobs();
        for (var i = 0; i < CleanupFailedJobs.PageSize * 2 + 10; i++)
        {
            var age = i % 3 == 0 ? Retention - TimeSpan.FromDays(1) : Retention + TimeSpan.FromDays(1);
            failed.Add($"job-{i}", Now - age);
        }

        var expectedKept = failed.RemainingIds.Where((_, i) => i % 3 == 0).ToList();

        await CreateCleanup(failed).RunAsync(CancellationToken.None);

        Assert.Equal(expectedKept, failed.RemainingIds);
        Assert.True(failed.PageRequests > 1);
    }

    [Fact]
    public async Task RunAsync_DeleteRefused_SkipsJobWithoutLooping()
    {
        var failed = new FakeFailedJobs { RefuseDelete = true };
        failed.Add("old", Now - Retention - TimeSpan.FromDays(1));

        await CreateCleanup(failed).RunAsync(CancellationToken.None);

        Assert.Equal(["old"], failed.RemainingIds);
    }

    [Fact]
    public async Task RunAsync_Cancelled_Throws()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => CreateCleanup(new FakeFailedJobs()).RunAsync(cancellation.Token));
    }

    private static CleanupFailedJobs CreateCleanup(FakeFailedJobs failed)
    {
        var storage = new Mock<JobStorage>();
        storage.Setup(s => s.GetMonitoringApi()).Returns(failed.MonitoringApi);
        var timeProvider = new Mock<TimeProvider>();
        timeProvider.Setup(t => t.GetUtcNow()).Returns(Now);

        return new CleanupFailedJobs(
            storage.Object,
            failed.Client,
            timeProvider.Object,
            Options.Create(new JobsOptions { FailedRetention = Retention }),
            new RecordingLogger<CleanupFailedJobs>());
    }

    /// <summary>
    /// A Failed list that pages like the monitoring API; deleting a job removes it from the list.
    /// </summary>
    private sealed class FakeFailedJobs
    {
        private readonly List<KeyValuePair<string, FailedJobDto>> jobs = [];

        public FakeFailedJobs()
        {
            var monitoring = new Mock<IMonitoringApi>();
            monitoring
                .Setup(m => m.FailedJobs(It.IsAny<int>(), It.IsAny<int>()))
                .Returns<int, int>((from, count) =>
                {
                    PageRequests++;
                    return new JobList<FailedJobDto>(jobs.Skip(from).Take(count).ToList());
                });
            MonitoringApi = monitoring.Object;

            var client = new Mock<IBackgroundJobClient>();
            client
                .Setup(c => c.ChangeState(It.IsAny<string>(), It.IsAny<DeletedState>(), It.IsAny<string>()))
                .Returns<string, IState, string>((id, _, _) =>
                {
                    if (RefuseDelete)
                    {
                        return false;
                    }

                    DeletedIds.Add(id);
                    return jobs.RemoveAll(job => job.Key == id) > 0;
                });
            Client = client.Object;
        }

        public bool RefuseDelete { get; init; }

        public int PageRequests { get; private set; }

        public IMonitoringApi MonitoringApi { get; }

        public IBackgroundJobClient Client { get; }

        public List<string> DeletedIds { get; } = [];

        public List<string> RemainingIds => jobs.Select(job => job.Key).ToList();

        public void Add(string id, DateTimeOffset? failedAt) =>
            jobs.Add(new(id, new FailedJobDto { FailedAt = failedAt?.UtcDateTime }));
    }
}

using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Infrastructure.Jobs;
using Hangfire;
using Hangfire.Common;
using Hangfire.States;
using Microsoft.Extensions.Logging;
using Moq;

namespace EducationPlatform.UnitTests.Infrastructure.Jobs;

public sealed class HangfireJobSchedulerTests
{
    private static readonly DateTimeOffset RunAt = new(2026, 12, 4, 10, 5, 0, TimeSpan.Zero);

    [Fact]
    public void EnqueueAndSchedule_BeforeHandOver_NothingReachesHangfire()
    {
        var (scheduler, client, _) = CreateScheduler();

        scheduler.Enqueue(new TestJob(Guid.NewGuid()));
        scheduler.Schedule(new TestJob(Guid.NewGuid()), RunAt);

        Assert.Equal(2, scheduler.PendingCount);
        client.Verify(c => c.Create(It.IsAny<Job>(), It.IsAny<IState>()), Times.Never);
    }

    [Fact]
    public void HandOver_Enqueued_CreatesEnqueuedDispatcherJobWithPayload()
    {
        var (scheduler, client, _) = CreateScheduler();
        var job = new TestJob(Guid.NewGuid());

        scheduler.Enqueue(job);
        scheduler.HandOver();

        client.Verify(
            c => c.Create(
                It.Is<Job>(created => created.Type == typeof(JobDispatcher<TestJob>) && Equals(created.Args[0], job)),
                It.IsAny<EnqueuedState>()),
            Times.Once);
        Assert.Equal(0, scheduler.PendingCount);
    }

    [Fact]
    public void HandOver_Scheduled_CreatesScheduledStateAtRunAt()
    {
        var (scheduler, client, _) = CreateScheduler();

        scheduler.Schedule(new TestJob(Guid.NewGuid()), RunAt);
        scheduler.HandOver();

        client.Verify(
            c => c.Create(
                It.Is<Job>(created => created.Type == typeof(JobDispatcher<TestJob>)),
                It.Is<ScheduledState>(state => state.EnqueueAt == RunAt.UtcDateTime)),
            Times.Once);
    }

    [Fact]
    public void Discard_ClearsBufferSoLaterHandOverCreatesNothing()
    {
        var (scheduler, client, _) = CreateScheduler();

        scheduler.Enqueue(new TestJob(Guid.NewGuid()));
        scheduler.Discard();
        scheduler.HandOver();

        Assert.Equal(0, scheduler.PendingCount);
        client.Verify(c => c.Create(It.IsAny<Job>(), It.IsAny<IState>()), Times.Never);
    }

    [Fact]
    public void HandOver_Twice_HandsEachJobOverOnce()
    {
        var (scheduler, client, _) = CreateScheduler();

        scheduler.Enqueue(new TestJob(Guid.NewGuid()));
        scheduler.HandOver();
        scheduler.HandOver();

        client.Verify(c => c.Create(It.IsAny<Job>(), It.IsAny<IState>()), Times.Once);
    }

    [Fact]
    public void HandOver_HangfireThrows_LogsErrorDoesNotThrowAndContinues()
    {
        var (scheduler, client, logger) = CreateScheduler();
        client
            .SetupSequence(c => c.Create(It.IsAny<Job>(), It.IsAny<IState>()))
            .Throws(new InvalidOperationException("storage down"))
            .Returns("2");

        scheduler.Enqueue(new TestJob(Guid.NewGuid()));
        scheduler.Enqueue(new TestJob(Guid.NewGuid()));

        var exception = Record.Exception(scheduler.HandOver);

        Assert.Null(exception);
        client.Verify(c => c.Create(It.IsAny<Job>(), It.IsAny<IState>()), Times.Exactly(2));
        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Contains(nameof(TestJob), entry.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Enqueue_UnregisteredJobType_Throws()
    {
        var (scheduler, _, _) = CreateScheduler(registerJob: false);

        Assert.Throws<InvalidOperationException>(() => scheduler.Enqueue(new TestJob(Guid.NewGuid())));
    }

    private static (HangfireJobScheduler Scheduler, Mock<IBackgroundJobClient> Client, RecordingLogger<HangfireJobScheduler> Logger)
        CreateScheduler(bool registerJob = true)
    {
        var registry = new JobRegistry();
        if (registerJob)
        {
            registry.AddJob(typeof(TestJob), maxAttempts: null);
        }

        var client = new Mock<IBackgroundJobClient>();
        client.Setup(c => c.Create(It.IsAny<Job>(), It.IsAny<IState>())).Returns("1");
        var logger = new RecordingLogger<HangfireJobScheduler>();

        return (new HangfireJobScheduler(client.Object, registry, logger), client, logger);
    }

    public sealed record TestJob(Guid Id) : IJob;
}

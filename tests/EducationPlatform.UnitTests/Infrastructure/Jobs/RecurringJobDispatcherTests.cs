using System.Diagnostics;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Infrastructure.Jobs;
using Hangfire;
using Microsoft.Extensions.Logging;
using Moq;

namespace EducationPlatform.UnitTests.Infrastructure.Jobs;

public sealed class RecurringJobDispatcherTests
{
    [Fact]
    public async Task RunAsync_CallsRecurringJobWithToken()
    {
        var job = new Mock<IRecurringJob>();
        using var cancellation = new CancellationTokenSource();
        var dispatcher = new RecurringJobDispatcher<IRecurringJob>(
            job.Object,
            new RecordingLogger<RecurringJobDispatcher<IRecurringJob>>());

        await dispatcher.RunAsync(cancellation.Token);

        job.Verify(j => j.RunAsync(cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task RunAsync_JobThrows_RethrowsLogsErrorAndMarksTraceFailed()
    {
        var job = new Mock<IRecurringJob>();
        job.Setup(j => j.RunAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("storage down"));
        var logger = new RecordingLogger<RecurringJobDispatcher<IRecurringJob>>();
        var dispatcher = new RecurringJobDispatcher<IRecurringJob>(job.Object, logger);
        var activities = new List<Activity>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == JobsTelemetry.SourceName,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = activities.Add,
        };
        ActivitySource.AddActivityListener(listener);

        await Assert.ThrowsAsync<InvalidOperationException>(() => dispatcher.RunAsync(CancellationToken.None));

        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.IsType<InvalidOperationException>(entry.Exception);
        var activity = Assert.Single(activities, a => a.OperationName == JobsTelemetry.RunActivityName
            && Equals(a.GetTagItem(JobsTelemetry.JobTypeTag), nameof(IRecurringJob)));
        Assert.Equal(ActivityStatusCode.Error, activity.Status);
        Assert.Equal(JobsTelemetry.OutcomeFailed, activity.GetTagItem(JobsTelemetry.JobOutcomeTag));
    }

    [Fact]
    public async Task RunAsync_CancelledByShutdown_RethrowsAndLogsInformationNotError()
    {
        using var cancellation = new CancellationTokenSource();
        var job = new Mock<IRecurringJob>();
        job
            .Setup(j => j.RunAsync(It.IsAny<CancellationToken>()))
            .Returns<CancellationToken>(token =>
            {
                cancellation.Cancel();
                token.ThrowIfCancellationRequested();
                return Task.CompletedTask;
            });
        var logger = new RecordingLogger<RecurringJobDispatcher<IRecurringJob>>();
        var dispatcher = new RecurringJobDispatcher<IRecurringJob>(job.Object, logger);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => dispatcher.RunAsync(cancellation.Token));

        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Information, entry.Level);
    }

    [Fact]
    public void RunAsync_DisallowsConcurrentExecutionAndHasNoRetryAttribute()
    {
        var method = typeof(RecurringJobDispatcher<IRecurringJob>).GetMethod(nameof(RecurringJobDispatcher<IRecurringJob>.RunAsync))!;

        Assert.Single(method.GetCustomAttributes(typeof(DisableConcurrentExecutionAttribute), inherit: true));
        Assert.Empty(method.GetCustomAttributes(typeof(AutomaticRetryAttribute), inherit: true));
        Assert.Empty(typeof(RecurringJobDispatcher<IRecurringJob>).GetCustomAttributes(typeof(AutomaticRetryAttribute), inherit: true));
    }
}

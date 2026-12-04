using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Infrastructure.Jobs;
using Microsoft.Extensions.Logging;
using Moq;

namespace EducationPlatform.UnitTests.Infrastructure.Jobs;

public sealed class JobDispatcherTests
{
    private const string SensitiveValue = "student@example.com";

    [Fact]
    public async Task RunAsync_CallsHandlerWithPayloadAndToken()
    {
        var handler = new Mock<IJobHandler<TestJob>>();
        var job = new TestJob(Guid.NewGuid(), SensitiveValue);
        using var cancellation = new CancellationTokenSource();
        var dispatcher = new JobDispatcher<TestJob>(handler.Object, new RecordingLogger<JobDispatcher<TestJob>>());

        await dispatcher.RunAsync(job, context: null, cancellation.Token);

        handler.Verify(h => h.HandleAsync(job, cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task RunAsync_HandlerThrows_RethrowsAndLogsErrorWithoutPayload()
    {
        var handler = new Mock<IJobHandler<TestJob>>();
        handler
            .Setup(h => h.HandleAsync(It.IsAny<TestJob>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("LiveKit unavailable"));
        var logger = new RecordingLogger<JobDispatcher<TestJob>>();
        var dispatcher = new JobDispatcher<TestJob>(handler.Object, logger);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => dispatcher.RunAsync(new TestJob(Guid.NewGuid(), SensitiveValue), null, CancellationToken.None));

        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Contains(nameof(TestJob), entry.Message, StringComparison.Ordinal);
        Assert.IsType<InvalidOperationException>(entry.Exception);
        Assert.DoesNotContain(SensitiveValue, entry.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(
            entry.State,
            pair => pair.Value?.ToString()?.Contains(SensitiveValue, StringComparison.Ordinal) == true);
    }

    [Fact]
    public async Task RunAsync_CancelledByShutdown_RethrowsAndLogsInformation()
    {
        using var cancellation = new CancellationTokenSource();
        var handler = new Mock<IJobHandler<TestJob>>();
        handler
            .Setup(h => h.HandleAsync(It.IsAny<TestJob>(), It.IsAny<CancellationToken>()))
            .Returns<TestJob, CancellationToken>((_, token) =>
            {
                cancellation.Cancel();
                token.ThrowIfCancellationRequested();
                return Task.CompletedTask;
            });
        var logger = new RecordingLogger<JobDispatcher<TestJob>>();
        var dispatcher = new JobDispatcher<TestJob>(handler.Object, logger);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => dispatcher.RunAsync(new TestJob(Guid.NewGuid(), SensitiveValue), null, cancellation.Token));

        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Information, entry.Level);
    }

    [Fact]
    public async Task RunAsync_Succeeds_LogsNothing()
    {
        var logger = new RecordingLogger<JobDispatcher<TestJob>>();
        var dispatcher = new JobDispatcher<TestJob>(new Mock<IJobHandler<TestJob>>().Object, logger);

        await dispatcher.RunAsync(new TestJob(Guid.NewGuid(), SensitiveValue), null, CancellationToken.None);

        Assert.Empty(logger.Entries);
    }

    public sealed record TestJob(Guid Id, string Note) : IJob;
}

using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Infrastructure.Jobs;
using Hangfire;
using Hangfire.Common;
using Hangfire.Storage;
using Microsoft.Extensions.Options;
using Moq;

namespace EducationPlatform.UnitTests.Infrastructure.Jobs;

public sealed class RecurringJobRegistrarTests
{
    [Fact]
    public async Task StartAsync_AddsEachRegisteredJobWithCronUtcAndRelaxedMisfire()
    {
        var registry = new JobRegistry();
        registry.AddRecurringJob("tests.first", typeof(FirstJob), "*/5 * * * *");
        registry.AddRecurringJob("tests.second", typeof(SecondJob), "0 3 * * *");
        var (registrar, manager) = CreateRegistrar(registry, storedIds: []);

        await registrar.StartAsync(CancellationToken.None);

        VerifyAdded(manager, "tests.first", typeof(RecurringJobDispatcher<FirstJob>), "*/5 * * * *");
        VerifyAdded(manager, "tests.second", typeof(RecurringJobDispatcher<SecondJob>), "0 3 * * *");
    }

    [Fact]
    public async Task StartAsync_CronOverride_ReplacesRegisteredCron()
    {
        var registry = new JobRegistry();
        registry.AddRecurringJob("tests.first", typeof(FirstJob), "0 3 * * *");
        var overrides = new Dictionary<string, string>(StringComparer.Ordinal) { ["tests.first"] = "* * * * *" };
        var (registrar, manager) = CreateRegistrar(registry, storedIds: [], overrides);

        await registrar.StartAsync(CancellationToken.None);

        VerifyAdded(manager, "tests.first", typeof(RecurringJobDispatcher<FirstJob>), "* * * * *");
    }

    [Fact]
    public async Task StartAsync_StoredJobNoLongerRegistered_IsRemoved()
    {
        var registry = new JobRegistry();
        registry.AddRecurringJob("tests.first", typeof(FirstJob), "0 3 * * *");
        var (registrar, manager) = CreateRegistrar(registry, storedIds: ["tests.first", "tests.retired"]);

        await registrar.StartAsync(CancellationToken.None);

        manager.Verify(m => m.RemoveIfExists("tests.retired"), Times.Once);
        manager.Verify(m => m.RemoveIfExists("tests.first"), Times.Never);
    }

    [Fact]
    public async Task StartAsync_JobBuiltForDispatcherRunAsyncWithoutPayload()
    {
        var registry = new JobRegistry();
        registry.AddRecurringJob("tests.first", typeof(FirstJob), "0 3 * * *");
        var (registrar, manager) = CreateRegistrar(registry, storedIds: []);
        Job? added = null;
        manager
            .Setup(m => m.AddOrUpdate("tests.first", It.IsAny<Job>(), It.IsAny<string>(), It.IsAny<RecurringJobOptions>()))
            .Callback<string, Job, string, RecurringJobOptions>((_, job, _, _) => added = job);

        await registrar.StartAsync(CancellationToken.None);

        var expected = Job.FromExpression<RecurringJobDispatcher<FirstJob>>(
            dispatcher => dispatcher.RunAsync(CancellationToken.None));
        Assert.NotNull(added);
        Assert.Equal(expected.Type, added.Type);
        Assert.Equal(expected.Method, added.Method);
        Assert.Equal(expected.Args, added.Args);
    }

    private static void VerifyAdded(Mock<IRecurringJobManager> manager, string id, Type dispatcherType, string cron) =>
        manager.Verify(
            m => m.AddOrUpdate(
                id,
                It.Is<Job>(job => job.Type == dispatcherType),
                cron,
                It.Is<RecurringJobOptions>(options =>
                    options.TimeZone == TimeZoneInfo.Utc
                    && options.MisfireHandling == MisfireHandlingMode.Relaxed)),
            Times.Once);

    private static (RecurringJobRegistrar Registrar, Mock<IRecurringJobManager> Manager) CreateRegistrar(
        JobRegistry registry,
        HashSet<string> storedIds,
        Dictionary<string, string>? overrides = null)
    {
        var connection = new Mock<IStorageConnection>();
        connection.Setup(c => c.GetAllItemsFromSet(RecurringJobRegistrar.RecurringJobsSetKey)).Returns(storedIds);
        var storage = new Mock<JobStorage>();
        storage.Setup(s => s.GetConnection()).Returns(connection.Object);
        var manager = new Mock<IRecurringJobManager>();

        var options = Options.Create(new JobsOptions
        {
            Recurring = overrides ?? new Dictionary<string, string>(StringComparer.Ordinal),
        });

        var registrar = new RecurringJobRegistrar(
            manager.Object,
            storage.Object,
            registry,
            options,
            new RecordingLogger<RecurringJobRegistrar>());

        return (registrar, manager);
    }

    public sealed class FirstJob : IRecurringJob
    {
        public Task RunAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    public sealed class SecondJob : IRecurringJob
    {
        public Task RunAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}

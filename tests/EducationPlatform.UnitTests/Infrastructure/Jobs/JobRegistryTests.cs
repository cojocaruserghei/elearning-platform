using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Infrastructure.Jobs;

namespace EducationPlatform.UnitTests.Infrastructure.Jobs;

public sealed class JobRegistryTests
{
    [Fact]
    public void AddJob_WithLimit_GetMaxAttemptsReturnsIt()
    {
        var registry = new JobRegistry();

        registry.AddJob(typeof(TestJob), maxAttempts: 3);

        Assert.True(registry.IsRegistered(typeof(TestJob)));
        Assert.Equal(3, registry.GetMaxAttempts(typeof(TestJob), defaultMaxAttempts: 5));
    }

    [Fact]
    public void AddJob_WithoutLimit_GetMaxAttemptsReturnsDefault()
    {
        var registry = new JobRegistry();

        registry.AddJob(typeof(TestJob), maxAttempts: null);

        Assert.Equal(5, registry.GetMaxAttempts(typeof(TestJob), defaultMaxAttempts: 5));
    }

    [Fact]
    public void GetMaxAttempts_UnknownType_ReturnsDefault()
    {
        Assert.Equal(7, new JobRegistry().GetMaxAttempts(typeof(TestJob), defaultMaxAttempts: 7));
    }

    [Fact]
    public void AddJob_Duplicate_Throws()
    {
        var registry = new JobRegistry();
        registry.AddJob(typeof(TestJob), maxAttempts: null);

        Assert.Throws<InvalidOperationException>(() => registry.AddJob(typeof(TestJob), maxAttempts: 2));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(21)]
    public void AddJob_LimitOutOfRange_Throws(int maxAttempts)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new JobRegistry().AddJob(typeof(TestJob), maxAttempts));
    }

    [Fact]
    public void AddJob_TypeIsNotAJob_Throws()
    {
        Assert.Throws<ArgumentException>(() => new JobRegistry().AddJob(typeof(string), maxAttempts: null));
    }

    [Fact]
    public void AddRecurringJob_Valid_IsListed()
    {
        var registry = new JobRegistry();

        registry.AddRecurringJob("jobs.cleanup-failed", typeof(TestRecurringJob), "0 3 * * *");

        var definition = Assert.Single(registry.RecurringJobs);
        Assert.Equal(new RecurringJobDefinition("jobs.cleanup-failed", typeof(TestRecurringJob), "0 3 * * *"), definition);
    }

    [Fact]
    public void AddRecurringJob_DuplicateId_Throws()
    {
        var registry = new JobRegistry();
        registry.AddRecurringJob("jobs.test", typeof(TestRecurringJob), "0 3 * * *");

        Assert.Throws<InvalidOperationException>(
            () => registry.AddRecurringJob("jobs.test", typeof(TestRecurringJob), "0 4 * * *"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("cleanup")]
    [InlineData("Jobs.Cleanup")]
    [InlineData("jobs.cleanup.failed")]
    public void AddRecurringJob_BadId_Throws(string id)
    {
        Assert.Throws<ArgumentException>(
            () => new JobRegistry().AddRecurringJob(id, typeof(TestRecurringJob), "0 3 * * *"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("0 3 * *")]
    [InlineData("*/15 * * * * *")]
    [InlineData("0 3 * * * ; rm")]
    [InlineData("daily")]
    public void AddRecurringJob_InvalidCron_Throws(string cron)
    {
        Assert.Throws<ArgumentException>(
            () => new JobRegistry().AddRecurringJob("jobs.test", typeof(TestRecurringJob), cron));
    }

    [Fact]
    public void AddRecurringJob_TypeIsNotRecurring_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => new JobRegistry().AddRecurringJob("jobs.test", typeof(TestJob), "0 3 * * *"));
    }

    [Theory]
    [InlineData("* * * * *")]
    [InlineData("0 7 * * *")]
    [InlineData("*/5 1-5 * * MON-FRI")]
    [InlineData("0 0 1,15 * ?")]
    public void IsValidCron_FiveFieldExpressions_ReturnsTrue(string cron)
    {
        Assert.True(JobRegistry.IsValidCron(cron));
    }

    [Fact]
    public void ResolveRecurringJobs_AppliesOverrides()
    {
        var registry = new JobRegistry();
        registry.AddRecurringJob("jobs.a", typeof(TestRecurringJob), "0 3 * * *");
        registry.AddRecurringJob("jobs.b", typeof(TestRecurringJob), "0 4 * * *");

        var resolved = registry.ResolveRecurringJobs(new Dictionary<string, string> { ["jobs.a"] = "* * * * *" });

        Assert.Equal("* * * * *", resolved.Single(definition => definition.Id == "jobs.a").Cron);
        Assert.Equal("0 4 * * *", resolved.Single(definition => definition.Id == "jobs.b").Cron);
    }

    [Fact]
    public void ResolveRecurringJobs_UnknownOverride_Throws()
    {
        var registry = new JobRegistry();

        Assert.Throws<InvalidOperationException>(
            () => registry.ResolveRecurringJobs(new Dictionary<string, string> { ["jobs.unknown"] = "* * * * *" }));
    }

    private sealed record TestJob(Guid Id) : IJob;

    private sealed class TestRecurringJob : IRecurringJob
    {
        public Task RunAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}

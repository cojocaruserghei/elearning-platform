using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Infrastructure.Jobs;
using Microsoft.Extensions.Hosting;
using Moq;

namespace EducationPlatform.UnitTests.Infrastructure.Jobs;

public sealed class JobsOptionsValidatorTests
{
    [Fact]
    public void Validate_Defaults_Succeeds()
    {
        var result = CreateValidator().Validate(null, new JobsOptions());

        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData("")]
    [InlineData("public")]
    [InlineData("PUBLIC")]
    public void Validate_SchemaMissingOrPublic_Fails(string schema)
    {
        var result = CreateValidator().Validate(null, new JobsOptions { Schema = schema });

        AssertFailsWith(result, "Schema");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(65)]
    public void Validate_WorkerCountOutOfRange_Fails(int workerCount)
    {
        var options = new JobsOptions { Server = new JobsServerOptions { WorkerCount = workerCount } };

        AssertFailsWith(CreateValidator().Validate(null, options), "WorkerCount");
    }

    [Theory]
    [InlineData(0.5)]
    [InlineData(61)]
    public void Validate_QueuePollIntervalOutOfRange_Fails(double seconds)
    {
        var options = new JobsOptions
        {
            Server = new JobsServerOptions { QueuePollInterval = TimeSpan.FromSeconds(seconds) },
        };

        AssertFailsWith(CreateValidator().Validate(null, options), "QueuePollInterval");
    }

    [Theory]
    [InlineData(0.5)]
    [InlineData(61)]
    public void Validate_SchedulePollingIntervalOutOfRange_Fails(double seconds)
    {
        var options = new JobsOptions
        {
            Server = new JobsServerOptions { SchedulePollingInterval = TimeSpan.FromSeconds(seconds) },
        };

        AssertFailsWith(CreateValidator().Validate(null, options), "SchedulePollingInterval");
    }

    [Theory]
    [InlineData(0.5)]
    [InlineData(301)]
    public void Validate_ShutdownTimeoutOutOfRange_Fails(double seconds)
    {
        var options = new JobsOptions
        {
            Server = new JobsServerOptions { ShutdownTimeout = TimeSpan.FromSeconds(seconds) },
        };

        AssertFailsWith(CreateValidator().Validate(null, options), "ShutdownTimeout");
    }

    [Theory]
    [InlineData(0.5)]
    [InlineData(1441)]
    public void Validate_InvisibilityTimeoutOutOfRange_Fails(double minutes)
    {
        var options = new JobsOptions { InvisibilityTimeout = TimeSpan.FromMinutes(minutes) };

        AssertFailsWith(CreateValidator().Validate(null, options), "InvisibilityTimeout");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(21)]
    public void Validate_DefaultMaxAttemptsOutOfRange_Fails(int attempts)
    {
        var options = new JobsOptions { DefaultMaxAttempts = attempts };

        AssertFailsWith(CreateValidator().Validate(null, options), "DefaultMaxAttempts");
    }

    [Fact]
    public void Validate_RetentionUnderOneDay_Fails()
    {
        var options = new JobsOptions
        {
            SucceededRetention = TimeSpan.FromHours(23),
            FailedRetention = TimeSpan.FromHours(1),
        };

        var result = CreateValidator().Validate(null, options);

        AssertFailsWith(result, "SucceededRetention");
        AssertFailsWith(result, "FailedRetention");
    }

    [Fact]
    public void Validate_DashboardPathWithoutSlash_Fails()
    {
        var options = new JobsOptions { Dashboard = new JobsDashboardOptions { Path = "hangfire" } };

        AssertFailsWith(CreateValidator().Validate(null, options), "Dashboard:Path");
    }

    [Fact]
    public void Validate_DashboardEnabledInDevelopment_Succeeds()
    {
        var options = new JobsOptions { Dashboard = new JobsDashboardOptions { Enabled = true } };

        var result = CreateValidator(Environments.Development).Validate(null, options);

        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public void Validate_DashboardEnabledOutsideDevelopment_Fails(string environment)
    {
        var options = new JobsOptions { Dashboard = new JobsDashboardOptions { Enabled = true } };

        AssertFailsWith(CreateValidator(environment).Validate(null, options), "Dashboard:Enabled");
    }

    [Fact]
    public void Validate_CronOverrideForRegisteredJob_Succeeds()
    {
        var registry = new JobRegistry();
        registry.AddRecurringJob("jobs.test", typeof(TestRecurringJob), "0 3 * * *");
        var options = new JobsOptions { Recurring = new() { ["jobs.test"] = "* * * * *" } };

        var result = CreateValidator(registry: registry).Validate(null, options);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void Validate_CronOverrideForUnknownJob_Fails()
    {
        var options = new JobsOptions { Recurring = new() { ["jobs.unknown"] = "* * * * *" } };

        AssertFailsWith(CreateValidator().Validate(null, options), "Jobs:Recurring:jobs.unknown");
    }

    [Fact]
    public void Validate_CronOverrideWithSeconds_Fails()
    {
        var registry = new JobRegistry();
        registry.AddRecurringJob("jobs.test", typeof(TestRecurringJob), "0 3 * * *");
        var options = new JobsOptions { Recurring = new() { ["jobs.test"] = "*/15 * * * * *" } };

        AssertFailsWith(CreateValidator(registry: registry).Validate(null, options), "5 fields");
    }

    private static JobsOptionsValidator CreateValidator(
        string environmentName = "Production",
        JobRegistry? registry = null)
    {
        var environment = new Mock<IHostEnvironment>();
        environment.SetupGet(e => e.EnvironmentName).Returns(environmentName);

        return new JobsOptionsValidator(environment.Object, registry ?? new JobRegistry());
    }

    private static void AssertFailsWith(
        Microsoft.Extensions.Options.ValidateOptionsResult result,
        string expectedText)
    {
        Assert.True(result.Failed);
        Assert.Contains(result.Failures!, failure => failure.Contains(expectedText, StringComparison.Ordinal));
    }

    private sealed class TestRecurringJob : IRecurringJob
    {
        public Task RunAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}

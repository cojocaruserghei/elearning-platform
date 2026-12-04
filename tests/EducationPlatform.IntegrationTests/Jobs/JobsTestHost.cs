using EducationPlatform.Infrastructure.Jobs;
using EducationPlatform.Infrastructure.Persistence;
using Hangfire;
using Hangfire.AspNetCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;

namespace EducationPlatform.IntegrationTests.Jobs;

/// <summary>
/// The production job registrations (<c>AddBackgroundJobs</c>, the post-commit interceptor) on a test
/// database, with test jobs and fast polling. Servers are started by the test, so a "restart" is
/// disposing one host and server and building another against the same database.
/// </summary>
public sealed class JobsTestHost : IDisposable
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(1);

    private readonly List<BackgroundJobServer> servers = [];

    public static readonly TimeSpan ShutdownTimeout = TimeSpan.FromSeconds(5);

    public JobsTestHost(
        string connectionString,
        Action<IServiceCollection>? configure = null,
        IReadOnlyDictionary<string, string?>? settings = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:education-platform-db"] = connectionString,
                ["Jobs:Server:Enabled"] = "false",
                ["Jobs:Server:QueuePollInterval"] = PollInterval.ToString(),
                ["Jobs:Server:SchedulePollingInterval"] = PollInterval.ToString(),
            })
            .AddInMemoryCollection(settings ?? new Dictionary<string, string?>())
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IHostEnvironment>(new HostingEnvironment { EnvironmentName = Environments.Development });

        services.AddBackgroundJobs(configuration);
        services.AddJob<RecordingJob, RecordingJobHandler>();
        services.AddJob<FailingJob, FailingJobHandler>(maxAttempts: FailingJob.MaxAttempts);
        configure?.Invoke(services);

        services.AddDbContext<EducationPlatformDbContext>((provider, options) =>
            options.UseNpgsql(connectionString)
                .AddInterceptors(provider.GetRequiredService<PendingJobsInterceptor>()));

        Services = services.BuildServiceProvider(validateScopes: true);
    }

    public ServiceProvider Services { get; }

    public JobStorage Storage => Services.GetRequiredService<JobStorage>();

    public BackgroundJobServer StartServer(string name)
    {
        var server = new BackgroundJobServer(
            new BackgroundJobServerOptions
            {
                ServerName = $"{name}-{Guid.NewGuid():N}",
                WorkerCount = 2,
                SchedulePollingInterval = PollInterval,
                ShutdownTimeout = ShutdownTimeout,
                Activator = new AspNetCoreJobActivator(Services.GetRequiredService<IServiceScopeFactory>()),
            },
            Storage);

        servers.Add(server);
        return server;
    }

    public void Dispose()
    {
        foreach (var server in servers)
        {
            server.Dispose();
        }

        Services.Dispose();
    }
}

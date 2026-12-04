using EducationPlatform.Application.Common.Jobs;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace EducationPlatform.Infrastructure.Jobs;

public static class JobsServiceCollectionExtensions
{
    /// <summary>
    /// Adds Hangfire with PostgreSQL storage (schema from <c>Jobs:Schema</c>) and, when
    /// <c>Jobs:Server:Enabled</c>, a Hangfire server in this instance (research R1, R2, R7).
    /// </summary>
    public static IServiceCollection AddBackgroundJobs(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString =
            configuration.GetConnectionString("education-platform-db")
            ?? throw new InvalidOperationException(
                "PostgreSQL connection string is missing.");

        var section = configuration.GetSection(JobsOptions.SectionName);

        var registry = GetOrAddRegistry(services);

        services.AddScoped<HangfireJobScheduler>();
        services.AddScoped<IJobScheduler>(provider => provider.GetRequiredService<HangfireJobScheduler>());
        services.AddScoped<PendingJobsInterceptor>();

        services.TryAddSingleton(TimeProvider.System);
        services.AddHostedService<RecurringJobRegistrar>();
        services.AddRecurringJob<CleanupFailedJobs>(CleanupFailedJobs.RecurringJobId, CleanupFailedJobs.Cron);

        services.AddSingleton<IValidateOptions<JobsOptions>, JobsOptionsValidator>();
        services.AddOptions<JobsOptions>()
            .Bind(section)
            .ValidateOnStart();

        services.AddHangfire((provider, hangfire) =>
        {
            var options = provider.GetRequiredService<IOptions<JobsOptions>>().Value;

            var storage = hangfire
                .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
                .UseSimpleAssemblyNameTypeSerializer()
                .UseRecommendedSerializerSettings()
                .UsePostgreSqlStorage(
                    bootstrapper => bootstrapper.UseNpgsqlConnection(connectionString),
                    new PostgreSqlStorageOptions
                    {
                        SchemaName = options.Schema,
                        PrepareSchemaIfNecessary = options.PrepareSchemaIfNecessary,
                        InvisibilityTimeout = options.InvisibilityTimeout,
                        QueuePollInterval = options.Server.QueuePollInterval,
                    });

            // Succeeded and Deleted jobs expire after this; Failed jobs are cleaned up separately (FR-008).
            storage.Entry.JobExpirationTimeout = options.SucceededRetention;

            UseRetryFilter(new JobRetryFilter(registry, options.DefaultMaxAttempts));
        });

        if (section.GetValue("Server:Enabled", defaultValue: true))
        {
            services.AddHangfireServer((provider, server) =>
            {
                var options = provider.GetRequiredService<IOptions<JobsOptions>>().Value;

                server.WorkerCount = options.Server.WorkerCount;
                server.SchedulePollingInterval = options.Server.SchedulePollingInterval;
                server.ShutdownTimeout = options.Server.ShutdownTimeout;
            });
        }

        return services;
    }

    /// <summary>
    /// Registers a one-off job type and its handler. <paramref name="maxAttempts"/> is the total number
    /// of runs before the job is marked Failed; <c>null</c> uses <c>Jobs:DefaultMaxAttempts</c>.
    /// </summary>
    public static IServiceCollection AddJob<TJob, THandler>(
        this IServiceCollection services,
        int? maxAttempts = null)
        where TJob : IJob
        where THandler : class, IJobHandler<TJob>
    {
        GetOrAddRegistry(services).AddJob(typeof(TJob), maxAttempts);
        services.AddScoped<IJobHandler<TJob>, THandler>();
        return services;
    }

    /// <summary>
    /// Registers a recurring job: <typeparamref name="T"/> is resolved in a new scope for each run,
    /// on the UTC cron schedule <paramref name="cron"/> (5 fields), which <c>Jobs:Recurring:&lt;id&gt;</c>
    /// can override. <c>RecurringJobRegistrar</c> adds it to Hangfire at startup.
    /// </summary>
    public static IServiceCollection AddRecurringJob<T>(
        this IServiceCollection services,
        string id,
        string cron)
        where T : class, IRecurringJob
    {
        GetOrAddRegistry(services).AddRecurringJob(id, typeof(T), cron);
        services.AddScoped<T>();
        return services;
    }

    /// <summary>
    /// Makes <see cref="JobRetryFilter"/> the only retry filter: Hangfire's global
    /// <see cref="AutomaticRetryAttribute"/> would otherwise also run (research R5).
    /// </summary>
    public static void UseRetryFilter(JobRetryFilter retryFilter)
    {
        var existing = GlobalJobFilters.Filters
            .Select(filter => filter.Instance)
            .Where(instance => instance is AutomaticRetryAttribute or JobRetryFilter)
            .ToList();

        foreach (var instance in existing)
        {
            GlobalJobFilters.Filters.Remove(instance);
        }

        GlobalJobFilters.Filters.Add(retryFilter);
    }

    /// <summary>
    /// The registry is filled while services are registered, so it is created once and stored as a
    /// singleton instance that later <c>AddJob</c> and <c>AddRecurringJob</c> calls find again.
    /// </summary>
    internal static JobRegistry GetOrAddRegistry(IServiceCollection services)
    {
        var existing = services
            .LastOrDefault(descriptor => descriptor.ServiceType == typeof(JobRegistry))
            ?.ImplementationInstance as JobRegistry;

        if (existing is not null)
        {
            return existing;
        }

        var registry = new JobRegistry();
        services.AddSingleton(registry);
        return registry;
    }
}

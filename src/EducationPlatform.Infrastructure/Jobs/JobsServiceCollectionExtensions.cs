using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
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

        GetOrAddRegistry(services);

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

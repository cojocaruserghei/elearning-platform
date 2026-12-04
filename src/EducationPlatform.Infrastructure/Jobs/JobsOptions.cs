namespace EducationPlatform.Infrastructure.Jobs;

/// <summary>
/// The <c>Jobs</c> configuration section (specs/015-background-jobs/contracts/configuration.md).
/// </summary>
public sealed class JobsOptions
{
    public const string SectionName = "Jobs";

    public string Schema { get; set; } = "hangfire";

    public bool PrepareSchemaIfNecessary { get; set; } = true;

    public JobsServerOptions Server { get; set; } = new();

    public TimeSpan InvisibilityTimeout { get; set; } = TimeSpan.FromMinutes(30);

    public int DefaultMaxAttempts { get; set; } = 5;

    public TimeSpan SucceededRetention { get; set; } = TimeSpan.FromDays(7);

    public TimeSpan FailedRetention { get; set; } = TimeSpan.FromDays(30);

    public JobsDashboardOptions Dashboard { get; set; } = new();

    /// <summary>Cron overrides keyed by recurring job ID.</summary>
    public Dictionary<string, string> Recurring { get; set; } = new(StringComparer.Ordinal);
}

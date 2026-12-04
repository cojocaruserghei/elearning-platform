using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace EducationPlatform.Infrastructure.Jobs;

/// <summary>
/// Tracing and metrics for background jobs. ServiceDefaults registers <see cref="SourceName"/>
/// as both an activity source and a meter.
/// </summary>
public static class JobsTelemetry
{
    public const string SourceName = "EducationPlatform.Jobs";

    public const string RunActivityName = "job.run";

    public const string JobTypeTag = "job.type";
    public const string JobIdTag = "job.id";
    public const string JobAttemptTag = "job.attempt";
    public const string JobOutcomeTag = "job.outcome";

    public const string OutcomeSucceeded = "succeeded";
    public const string OutcomeFailed = "failed";
    public const string OutcomeCancelled = "cancelled";

    public static readonly ActivitySource ActivitySource = new(SourceName);

    private static readonly Meter Meter = new(SourceName);

    private static readonly Counter<long> Succeeded =
        Meter.CreateCounter<long>("jobs.succeeded", description: "Background job runs that succeeded.");

    private static readonly Counter<long> Failed =
        Meter.CreateCounter<long>("jobs.failed", description: "Background job runs that threw.");

    public static void RecordSucceeded(string jobType) =>
        Succeeded.Add(1, new KeyValuePair<string, object?>(JobTypeTag, jobType));

    public static void RecordFailed(string jobType) =>
        Failed.Add(1, new KeyValuePair<string, object?>(JobTypeTag, jobType));
}

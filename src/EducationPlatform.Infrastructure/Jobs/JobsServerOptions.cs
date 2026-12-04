namespace EducationPlatform.Infrastructure.Jobs;

/// <summary>
/// The <c>Jobs:Server</c> configuration section: the Hangfire server inside this API instance.
/// </summary>
public sealed class JobsServerOptions
{
    public bool Enabled { get; set; } = true;

    public int WorkerCount { get; set; } = 4;

    public TimeSpan QueuePollInterval { get; set; } = TimeSpan.FromSeconds(5);

    public TimeSpan SchedulePollingInterval { get; set; } = TimeSpan.FromSeconds(5);

    public TimeSpan ShutdownTimeout { get; set; } = TimeSpan.FromSeconds(20);
}

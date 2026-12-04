namespace EducationPlatform.Application.Common.Jobs;

/// <summary>
/// A recurring job. It runs once per cron occurrence across all instances, never overlapping itself,
/// and is not retried: the next occurrence does the work.
/// </summary>
public interface IRecurringJob
{
    Task RunAsync(CancellationToken cancellationToken);
}

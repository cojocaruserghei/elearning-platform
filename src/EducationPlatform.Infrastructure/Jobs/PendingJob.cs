using Hangfire;

namespace EducationPlatform.Infrastructure.Jobs;

/// <summary>
/// A job buffered by <see cref="HangfireJobScheduler"/> until the unit of work commits.
/// </summary>
internal sealed record PendingJob(Type JobType, Func<IBackgroundJobClient, string> HandOver);

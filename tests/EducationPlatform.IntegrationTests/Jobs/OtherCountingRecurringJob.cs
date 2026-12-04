using EducationPlatform.Application.Common.Jobs;

namespace EducationPlatform.IntegrationTests.Jobs;

/// <summary>
/// A second recurring job type, recorded in the same <see cref="CountingRecurringJob.Runs"/>, to check
/// that different recurring jobs don't share the no-overlap lock.
/// </summary>
public sealed class OtherCountingRecurringJob : IRecurringJob
{
    public Task RunAsync(CancellationToken cancellationToken) => CountingRecurringJob.Runs.RunAsync(cancellationToken);
}

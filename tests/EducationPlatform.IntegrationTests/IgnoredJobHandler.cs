using EducationPlatform.Application.Common.Jobs;

namespace EducationPlatform.IntegrationTests;

/// <summary>Registers a job a test host enqueues but doesn't exercise.</summary>
internal sealed class IgnoredJobHandler<TJob> : IJobHandler<TJob>
    where TJob : IJob
{
    public Task HandleAsync(TJob job, CancellationToken cancellationToken) => Task.CompletedTask;
}

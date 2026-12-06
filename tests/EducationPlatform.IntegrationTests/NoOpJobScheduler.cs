using EducationPlatform.Application.Common.Jobs;

namespace EducationPlatform.IntegrationTests;

/// <summary>For handlers built by hand in tests that don't run jobs.</summary>
internal sealed class NoOpJobScheduler : IJobScheduler
{
    public void Enqueue<TJob>(TJob job)
        where TJob : IJob
    {
    }

    public void Schedule<TJob>(TJob job, DateTimeOffset runAt)
        where TJob : IJob
    {
    }
}

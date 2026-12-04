using EducationPlatform.Application.Common.Jobs;

namespace EducationPlatform.IntegrationTests.Jobs;

public sealed class FailingJobHandler : IJobHandler<FailingJob>
{
    public Task HandleAsync(FailingJob job, CancellationToken cancellationToken)
    {
        JobRuns.Record(job.Id);
        throw new InvalidOperationException("Test job failure.");
    }
}

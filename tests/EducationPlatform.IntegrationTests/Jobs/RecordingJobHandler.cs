using EducationPlatform.Application.Common.Jobs;

namespace EducationPlatform.IntegrationTests.Jobs;

public sealed class RecordingJobHandler : IJobHandler<RecordingJob>
{
    public Task HandleAsync(RecordingJob job, CancellationToken cancellationToken)
    {
        JobRuns.Record(job.Id);
        return Task.CompletedTask;
    }
}

using EducationPlatform.Application.Common.Jobs;

namespace EducationPlatform.IntegrationTests.Jobs;

public sealed class RecoveryJobHandler : IJobHandler<RecoveryJob>
{
    public async Task HandleAsync(RecoveryJob job, CancellationToken cancellationToken)
    {
        var attempt = RecoveryRuns.Start(job.Id);

        if (attempt == 1)
        {
            if (job.IgnoresCancellation)
            {
                // Stuck like a process that died: only the test releases it, at the end.
                await RecoveryRuns.WaitForReleaseAsync(job.Id);
                return;
            }

            try
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                RecoveryRuns.MarkCancelled(job.Id);
                throw;
            }
        }

        RecoveryRuns.Complete(job.Id);
    }
}

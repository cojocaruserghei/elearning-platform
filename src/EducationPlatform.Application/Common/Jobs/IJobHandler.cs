namespace EducationPlatform.Application.Common.Jobs;

/// <summary>
/// Runs one background job. Throw to request a retry; return normally on success.
/// A job can run more than once, so handlers MUST be idempotent.
/// </summary>
public interface IJobHandler<in TJob>
    where TJob : IJob
{
    Task HandleAsync(TJob job, CancellationToken cancellationToken);
}

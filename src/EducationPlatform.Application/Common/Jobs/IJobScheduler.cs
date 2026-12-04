namespace EducationPlatform.Application.Common.Jobs;

/// <summary>
/// Hands jobs to the background mechanism after the current unit of work commits.
/// Calls made before <c>IUnitOfWork.SaveChangesAsync</c> are buffered; a failed save discards them.
/// Compute <c>runAt</c> from the injected <see cref="TimeProvider"/>.
/// </summary>
public interface IJobScheduler
{
    void Enqueue<TJob>(TJob job)
        where TJob : IJob;

    void Schedule<TJob>(TJob job, DateTimeOffset runAt)
        where TJob : IJob;
}

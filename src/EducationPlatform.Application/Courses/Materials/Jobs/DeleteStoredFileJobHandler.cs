using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Jobs;

namespace EducationPlatform.Application.Courses.Materials.Jobs;

/// <summary>
/// Deletes a stored object. Deleting a missing object succeeds, so a re-run is safe; a storage error is
/// not caught, so the job retries.
/// </summary>
public sealed class DeleteStoredFileJobHandler(IFileStorage storage) : IJobHandler<DeleteStoredFileJob>
{
    public Task HandleAsync(DeleteStoredFileJob job, CancellationToken cancellationToken) =>
        storage.DeleteAsync(job.StorageKey, cancellationToken);
}

using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Jobs;

namespace EducationPlatform.Application.Courses.Materials.Jobs;

/// <summary>
/// Deletes a stored folder. Deleting an empty folder succeeds, so a re-run is safe; a storage error is not
/// caught, so the job retries.
/// </summary>
public sealed class DeleteStoredFolderJobHandler(IFileStorage storage) : IJobHandler<DeleteStoredFolderJob>
{
    public Task HandleAsync(DeleteStoredFolderJob job, CancellationToken cancellationToken) =>
        storage.DeleteByPrefixAsync(job.Prefix, cancellationToken);
}

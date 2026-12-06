using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Jobs;

namespace EducationPlatform.Application.Recordings.Jobs.DeleteRecordingFiles;

/// <summary>
/// Deletes every object under the recording's prefix: the playlist and its segments, or a failed
/// recording's partial files. An empty folder succeeds, so a re-run is safe; a storage error is not caught,
/// so the job retries.
/// </summary>
public sealed class DeleteRecordingFilesJobHandler(IFileStorage storage) : IJobHandler<DeleteRecordingFilesJob>
{
    public Task HandleAsync(DeleteRecordingFilesJob job, CancellationToken cancellationToken) =>
        storage.DeleteByPrefixAsync(job.StorageKeyPrefix, cancellationToken);
}

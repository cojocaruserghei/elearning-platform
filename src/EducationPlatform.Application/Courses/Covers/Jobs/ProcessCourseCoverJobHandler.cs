using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.Common.Storage;
using EducationPlatform.Application.Courses.Covers.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Materials.Jobs;
using Microsoft.Extensions.Logging;

namespace EducationPlatform.Application.Courses.Covers.Jobs;

/// <summary>
/// Turns a Scanning cover original into the course's cover (019 research R1), as
/// <c>ProcessAvatarUploadJobHandler</c> does for avatars: scan with ClamAV, decode, orient, crop and write
/// the card and banner WebP files, then swap them in. Idempotent: an upload that is no longer the pending one
/// only has its original deleted. When ClamAV can't be reached it throws, so the job retries and the old
/// cover stays (fail-closed, FR-004).
/// </summary>
public sealed class ProcessCourseCoverJobHandler(
    ICourseRepository courses,
    IFileStorage storage,
    IMalwareScanner scanner,
    ICourseCoverImageProcessor processor,
    IJobScheduler jobScheduler,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILogger<ProcessCourseCoverJobHandler> logger) : IJobHandler<ProcessCourseCoverJob>
{
    private const int Attempts = 2;

    public async Task HandleAsync(ProcessCourseCoverJob job, CancellationToken cancellationToken)
    {
        var originalKey = StorageKeys.CourseCoverOriginal(job.CourseId, job.UploadId);
        var course = await courses.GetByIdAsync(job.CourseId, cancellationToken);
        if (course is null || course.PendingCoverUploadId != job.UploadId || course.PendingCoverCrop is not { } crop)
        {
            // Replaced by a newer upload, removed, or the course is gone.
            await storage.DeleteAsync(originalKey, cancellationToken);
            return;
        }

        using var original = new MemoryStream();
        try
        {
            await using var stored = await storage.OpenReadAsync(originalKey, cancellationToken);
            await stored.CopyToAsync(original, cancellationToken);
        }
        catch (FileNotFoundException)
        {
            logger.LogWarning("Cover upload {UploadId} of course {CourseId} has no stored file.", job.UploadId, job.CourseId);
            await RejectAsync(job, originalKey, cancellationToken);
            return;
        }

        if (original.Length == 0 || original.Length > CourseCoverRules.MaxBytes)
        {
            await RejectAsync(job, originalKey, cancellationToken);
            return;
        }

        original.Position = 0;
        var scan = await scanner.ScanAsync(original, cancellationToken);
        if (!scan.IsClean)
        {
            // The signature goes to the log only, never to users.
            logger.LogWarning(
                "Cover upload {UploadId} of course {CourseId} is infected ({Signature}).",
                job.UploadId,
                job.CourseId,
                scan.Signature);
            await RejectAsync(job, originalKey, cancellationToken);
            return;
        }

        original.Position = 0;
        var kind = CoverImageType.Sniff(original);
        if (kind is null)
        {
            await RejectAsync(job, originalKey, cancellationToken);
            return;
        }

        original.Position = 0;
        var image = await processor.ProcessAsync(original, kind.Value, crop, cancellationToken);
        if (!image.Succeeded)
        {
            logger.LogInformation(
                "Cover upload {UploadId} of course {CourseId} was refused: {Reason}.",
                job.UploadId,
                job.CourseId,
                image.Rejection);
            await RejectAsync(job, originalKey, cancellationToken);
            return;
        }

        var cardKey = StorageKeys.CourseCover(job.CourseId, job.UploadId, CourseCoverSize.Card);
        var bannerKey = StorageKeys.CourseCover(job.CourseId, job.UploadId, CourseCoverSize.Banner);
        await PutAsync(cardKey, image.Card!, cancellationToken);
        await PutAsync(bannerKey, image.Banner!, cancellationToken);

        bool completed;
        try
        {
            completed = course.CompleteCoverUpload(job.UploadId, timeProvider.GetUtcNow(), out var previous);
            if (completed)
            {
                // Enqueued before the save, so the old folder is deleted only when the swap commits.
                if (previous is { } previousCover && previousCover != job.UploadId)
                {
                    jobScheduler.Enqueue(
                        new DeleteStoredFolderJob(StorageKeys.CourseCoverPrefix(job.CourseId, previousCover)));
                }

                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
        }
        catch (ConcurrencyConflictException)
        {
            completed = false;
        }

        if (!completed)
        {
            // A newer upload or a remove won the race; keep the new files only if they became the cover.
            unitOfWork.DiscardChanges();
            var current = await courses.GetByIdAsync(job.CourseId, cancellationToken);
            if (current?.CoverId != job.UploadId)
            {
                await storage.DeleteAsync(cardKey, cancellationToken);
                await storage.DeleteAsync(bannerKey, cancellationToken);
            }

            if (current?.PendingCoverUploadId != job.UploadId)
            {
                await storage.DeleteAsync(originalKey, cancellationToken);
            }

            return;
        }

        await storage.DeleteAsync(originalKey, cancellationToken);
        logger.LogInformation("Cover upload {UploadId} is now the cover of course {CourseId}.", job.UploadId, job.CourseId);
    }

    private async Task PutAsync(string key, byte[] webp, CancellationToken cancellationToken)
    {
        using var content = new MemoryStream(webp, writable: false);
        await storage.PutAsync(key, content, CourseCoverRules.ContentType, cancellationToken);
    }

    // Marks the upload Rejected (if it is still the pending one) and deletes its original after the save.
    private async Task RejectAsync(ProcessCourseCoverJob job, string originalKey, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            var course = await courses.GetByIdAsync(job.CourseId, cancellationToken);
            course?.RejectCoverUpload(job.UploadId, timeProvider.GetUtcNow());
            jobScheduler.Enqueue(new DeleteStoredFileJob(originalKey));

            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return;
            }
            catch (ConcurrencyConflictException) when (attempt < Attempts)
            {
                unitOfWork.DiscardChanges();
            }
        }
    }
}

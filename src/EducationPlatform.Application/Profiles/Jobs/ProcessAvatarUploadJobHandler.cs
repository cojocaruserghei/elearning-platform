using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.Common.Storage;
using EducationPlatform.Application.Courses.Materials.Jobs;
using EducationPlatform.Application.Profiles.Interfaces;
using EducationPlatform.Application.Profiles.Models;
using EducationPlatform.Application.Profiles.Services;
using Microsoft.Extensions.Logging;

namespace EducationPlatform.Application.Profiles.Jobs;

/// <summary>
/// Turns a Pending avatar original into the user's avatar (014 research R3): scan with ClamAV, decode,
/// orient, crop and resize to a WebP, then swap it in. Idempotent: an upload that is no longer the pending
/// one only has its original deleted. When ClamAV can't be reached it throws, so the job retries and the
/// old avatar stays (fail-closed).
/// </summary>
public sealed class ProcessAvatarUploadJobHandler(
    IUserProfileStore profiles,
    IFileStorage storage,
    IMalwareScanner scanner,
    IAvatarImageProcessor processor,
    IJobScheduler jobScheduler,
    IUnitOfWork unitOfWork,
    ProfileOptions options,
    ILogger<ProcessAvatarUploadJobHandler> logger) : IJobHandler<ProcessAvatarUploadJob>
{
    public async Task HandleAsync(ProcessAvatarUploadJob job, CancellationToken cancellationToken)
    {
        var originalKey = StorageKeys.AvatarOriginal(job.UserId, job.UploadId);
        var state = await profiles.GetAvatarStateAsync(job.UserId, cancellationToken);
        if (state is null || state.PendingAvatarKey != originalKey)
        {
            // Replaced by a newer upload, removed, or the user is gone.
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
            logger.LogWarning("Avatar upload {UploadId} of user {UserId} has no stored file.", job.UploadId, job.UserId);
            await RejectAsync(job, originalKey, cancellationToken);
            return;
        }

        if (original.Length == 0 || original.Length > options.AvatarMaxBytes)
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
                "Avatar upload {UploadId} of user {UserId} is infected ({Signature}).",
                job.UploadId,
                job.UserId,
                scan.Signature);
            await RejectAsync(job, originalKey, cancellationToken);
            return;
        }

        original.Position = 0;
        var kind = AvatarImageType.Sniff(original);
        if (kind is null)
        {
            await RejectAsync(job, originalKey, cancellationToken);
            return;
        }

        original.Position = 0;
        var image = await processor.ProcessAsync(original, kind.Value, cancellationToken);
        if (image.Webp is null)
        {
            logger.LogInformation(
                "Avatar upload {UploadId} of user {UserId} was refused: {Reason}.",
                job.UploadId,
                job.UserId,
                image.Rejection);
            await RejectAsync(job, originalKey, cancellationToken);
            return;
        }

        var avatarKey = StorageKeys.Avatar(job.UserId, job.UploadId);
        using (var webp = new MemoryStream(image.Webp, writable: false))
        {
            await storage.PutAsync(avatarKey, webp, ProfileRules.AvatarContentType, cancellationToken);
        }

        AvatarState? before;
        try
        {
            before = await profiles.CompleteAvatarAsync(job.UserId, originalKey, avatarKey, cancellationToken);
            if (before is not null)
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
        }
        catch (ConcurrencyConflictException)
        {
            before = null;
        }

        if (before is null)
        {
            // Another upload or a remove won the race; keep the new file only if it became the avatar.
            unitOfWork.DiscardChanges();
            var current = await profiles.GetAvatarStateAsync(job.UserId, cancellationToken);
            if (current?.AvatarKey != avatarKey)
            {
                await storage.DeleteAsync(avatarKey, cancellationToken);
            }

            if (current?.PendingAvatarKey != originalKey)
            {
                await storage.DeleteAsync(originalKey, cancellationToken);
            }

            return;
        }

        await storage.DeleteAsync(originalKey, cancellationToken);
        if (before.AvatarKey is { } previous && previous != avatarKey)
        {
            await storage.DeleteAsync(previous, cancellationToken);
        }

        logger.LogInformation("Avatar upload {UploadId} of user {UserId} is now their avatar.", job.UploadId, job.UserId);
    }

    private async Task RejectAsync(ProcessAvatarUploadJob job, string originalKey, CancellationToken cancellationToken)
    {
        try
        {
            if (await profiles.RejectAvatarAsync(job.UserId, originalKey, cancellationToken))
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
        }
        catch (ConcurrencyConflictException)
        {
            unitOfWork.DiscardChanges();
        }

        jobScheduler.Enqueue(new DeleteStoredFileJob(originalKey));
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

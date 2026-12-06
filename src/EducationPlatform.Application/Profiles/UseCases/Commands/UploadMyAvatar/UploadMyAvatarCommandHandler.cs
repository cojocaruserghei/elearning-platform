using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.Common.Storage;
using EducationPlatform.Application.Courses.Materials.Jobs;
using EducationPlatform.Application.Profiles.Interfaces;
using EducationPlatform.Application.Profiles.Jobs;
using EducationPlatform.Application.Profiles.Services;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EducationPlatform.Application.Profiles.UseCases.Commands.UploadMyAvatar;

/// <summary>
/// Stores an avatar original and hands it to <see cref="ProcessAvatarUploadJob"/> (research R2): size →
/// type by extension and magic bytes → store → mark Pending and enqueue in one save. The old avatar stays
/// until the job finishes; an older pending original is deleted. A failed save deletes the stored file.
/// </summary>
public sealed class UploadMyAvatarCommandHandler(
    ICurrentUser currentUser,
    IUserProfileStore profiles,
    IFileStorage storage,
    IJobScheduler jobScheduler,
    IUnitOfWork unitOfWork,
    ProfileOptions options,
    TimeProvider timeProvider,
    ILogger<UploadMyAvatarCommandHandler> logger)
    : IRequestHandler<UploadMyAvatarCommand, UploadMyAvatarResult>
{
    private const int Attempts = 2;

    public async Task<UploadMyAvatarResult> Handle(UploadMyAvatarCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return UploadMyAvatarResult.Failure(UploadMyAvatarError.NotFound);
        }

        if (request.Length > options.AvatarMaxBytes || request.Content.Length > options.AvatarMaxBytes)
        {
            return UploadMyAvatarResult.Failure(UploadMyAvatarError.TooLarge);
        }

        var (check, kind) = AvatarImageType.Check(request.Content, request.FileName);
        switch (check)
        {
            case AvatarTypeCheck.EmptyFile:
                return UploadMyAvatarResult.Failure(UploadMyAvatarError.EmptyFile);
            case AvatarTypeCheck.TypeNotAllowed:
                return UploadMyAvatarResult.Failure(UploadMyAvatarError.TypeNotAllowed);
            case AvatarTypeCheck.ContentMismatch:
                return UploadMyAvatarResult.Failure(UploadMyAvatarError.ContentMismatch);
        }

        var uploadId = Guid.CreateVersion7(timeProvider.GetUtcNow());
        var key = StorageKeys.AvatarOriginal(userId, uploadId);

        request.Content.Position = 0;
        await storage.PutAsync(key, request.Content, AvatarImageType.ContentTypeOf(kind!.Value), cancellationToken);

        try
        {
            for (var attempt = 1; ; attempt++)
            {
                var before = await profiles.StartAvatarUploadAsync(userId, key, cancellationToken);
                if (before is null)
                {
                    await DeleteStoredObjectAsync(key);
                    return UploadMyAvatarResult.Failure(UploadMyAvatarError.NotFound);
                }

                jobScheduler.Enqueue(new ProcessAvatarUploadJob(userId, uploadId));
                if (before.PendingAvatarKey is { } olderUpload)
                {
                    jobScheduler.Enqueue(new DeleteStoredFileJob(olderUpload));
                }

                try
                {
                    await unitOfWork.SaveChangesAsync(cancellationToken);
                    break;
                }
                catch (ConcurrencyConflictException) when (attempt < Attempts)
                {
                    unitOfWork.DiscardChanges();
                }
            }
        }
        catch
        {
            await DeleteStoredObjectAsync(key);
            throw;
        }

        logger.LogInformation(
            "User {UserId} uploaded avatar {UploadId} ({SizeBytes} bytes); it waits for its scan.",
            userId,
            uploadId,
            request.Content.Length);

        return UploadMyAvatarResult.Success();
    }

    // Best effort: an object left behind costs storage only, and nothing points at it.
    private async Task DeleteStoredObjectAsync(string key)
    {
        try
        {
            await storage.DeleteAsync(key, CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "A stored avatar original of a refused upload could not be deleted.");
        }
    }
}

using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.Common.Storage;
using EducationPlatform.Application.Courses.Covers.Jobs;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Materials.Jobs;
using EducationPlatform.Domain.Entities;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EducationPlatform.Application.Courses.Covers.UseCases.Commands.UploadCourseCover;

/// <summary>
/// Stores a cover original and hands it to <see cref="ProcessCourseCoverJob"/> (019 research R1): access →
/// type by magic bytes → crop → store → mark Scanning and enqueue in one save. The current cover stays until
/// the job finishes (FR-006); an older pending original is deleted. A save that meets a concurrent write
/// re-reads the course and tries once more (research R7). A failed save deletes the stored file.
/// </summary>
public sealed class UploadCourseCoverCommandHandler(
    ICurrentUser currentUser,
    ICourseRepository courses,
    IFileStorage storage,
    IJobScheduler jobScheduler,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILogger<UploadCourseCoverCommandHandler> logger)
    : IRequestHandler<UploadCourseCoverCommand, UploadCourseCoverResult>
{
    private const int Attempts = 2;

    public async Task<UploadCourseCoverResult> Handle(UploadCourseCoverCommand request, CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return UploadCourseCoverResult.Failure(UploadCourseCoverError.Forbidden);
        }

        var course = await courses.GetByIdAsync(request.CourseId, cancellationToken);
        if (course is null)
        {
            return UploadCourseCoverResult.Failure(UploadCourseCoverError.NotFound);
        }

        if (!CanManage(course))
        {
            return UploadCourseCoverResult.Failure(UploadCourseCoverError.Forbidden);
        }

        if (request.Length <= 0 || request.Content.Length == 0)
        {
            return UploadCourseCoverResult.Failure(UploadCourseCoverError.EmptyFile);
        }

        var kind = CoverImageType.Sniff(request.Content);
        if (kind is null)
        {
            return UploadCourseCoverResult.Failure(UploadCourseCoverError.UnsupportedType);
        }

        if (!CoverCropArea.IsValid(request.CropX, request.CropY, request.CropWidth, request.CropHeight))
        {
            return UploadCourseCoverResult.Failure(UploadCourseCoverError.InvalidCrop);
        }

        var crop = CoverCropArea.Create(request.CropX, request.CropY, request.CropWidth, request.CropHeight);
        var now = timeProvider.GetUtcNow();
        var uploadId = Guid.CreateVersion7(now);
        var key = StorageKeys.CourseCoverOriginal(course.Id, uploadId);

        request.Content.Position = 0;
        await storage.PutAsync(key, request.Content, CoverImageType.ContentTypeOf(kind.Value), cancellationToken);

        try
        {
            for (var attempt = 1; ; attempt++)
            {
                var replaced = course.StartCoverUpload(uploadId, crop, now);
                jobScheduler.Enqueue(new ProcessCourseCoverJob(course.Id, uploadId));
                if (replaced is { } olderUpload)
                {
                    jobScheduler.Enqueue(new DeleteStoredFileJob(StorageKeys.CourseCoverOriginal(course.Id, olderUpload)));
                }

                try
                {
                    await unitOfWork.SaveChangesAsync(cancellationToken);
                    break;
                }
                catch (ConcurrencyConflictException) when (attempt < Attempts)
                {
                    unitOfWork.DiscardChanges();
                    course = await courses.GetByIdAsync(request.CourseId, cancellationToken);
                    if (course is null || !CanManage(course))
                    {
                        await DeleteStoredObjectAsync(key);
                        return UploadCourseCoverResult.Failure(
                            course is null ? UploadCourseCoverError.NotFound : UploadCourseCoverError.Forbidden);
                    }
                }
            }
        }
        catch
        {
            await DeleteStoredObjectAsync(key);
            throw;
        }

        logger.LogInformation(
            "Cover upload {UploadId} of course {CourseId} ({SizeBytes} bytes) waits for its scan.",
            uploadId,
            course.Id,
            request.Content.Length);

        return UploadCourseCoverResult.Success();
    }

    // The owner or an Admin, in every course status (019 FR-002, research R8).
    private bool CanManage(Course course) =>
        currentUser.IsInRole("Admin") ||
        (currentUser.IsInRole("Teacher") && course.TeacherId == currentUser.UserId);

    // Best effort: an object left behind costs storage only, and nothing points at it.
    private async Task DeleteStoredObjectAsync(string key)
    {
        try
        {
            await storage.DeleteAsync(key, CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "A stored cover original of a refused upload could not be deleted.");
        }
    }
}

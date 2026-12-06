using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.Common.Storage;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Materials.Jobs;
using EducationPlatform.Application.Courses.Services;
using EducationPlatform.Domain.Entities;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EducationPlatform.Application.Courses.Materials.UseCases.Commands.UploadCourseMaterial;

/// <summary>
/// Stores a file and adds it as a <c>Pending</c> material, then hands it to the scan job (research R5):
/// access → Archived → size and type → quota pre-check → store → reserve quota and insert in one
/// transaction. A refusal or failure after the store deletes the object again.
/// </summary>
public sealed class UploadCourseMaterialCommandHandler(
    ICurrentUser currentUser,
    CourseContentAccess contentAccess,
    ICourseMaterialRepository materials,
    IFileStorage storage,
    IJobScheduler jobScheduler,
    IUnitOfWork unitOfWork,
    MaterialOptions options,
    TimeProvider timeProvider,
    ILogger<UploadCourseMaterialCommandHandler> logger)
    : IRequestHandler<UploadCourseMaterialCommand, UploadCourseMaterialResult>
{
    public async Task<UploadCourseMaterialResult> Handle(
        UploadCourseMaterialCommand request,
        CancellationToken cancellationToken)
    {
        var access = await contentAccess.ForChangeAsync(request.CourseId, cancellationToken);
        if (!access.Succeeded)
        {
            return UploadCourseMaterialResult.Failure(access.Error switch
            {
                CourseContentAccessError.Forbidden => UploadCourseMaterialError.Forbidden,
                CourseContentAccessError.CourseArchived => UploadCourseMaterialError.CourseArchived,
                _ => UploadCourseMaterialError.NotFound
            });
        }

        if (request.Length > CourseMaterial.MaxSizeBytes || request.Content.Length > CourseMaterial.MaxSizeBytes)
        {
            return UploadCourseMaterialResult.Failure(UploadCourseMaterialError.TooLarge);
        }

        var fileName = CourseMaterial.SanitizeFileName(request.FileName) ?? request.FileName;
        switch (FileTypeDetector.Check(request.Content, fileName))
        {
            case FileTypeCheck.EmptyFile:
                return UploadCourseMaterialResult.Failure(UploadCourseMaterialError.EmptyFile);
            case FileTypeCheck.ExtensionNotAllowed:
                return UploadCourseMaterialResult.Failure(UploadCourseMaterialError.ExtensionNotAllowed);
            case FileTypeCheck.ContentMismatch:
                return UploadCourseMaterialResult.Failure(UploadCourseMaterialError.ContentMismatch);
        }

        var size = request.Content.Length;
        var used = await materials.GetUsageBytesAsync(request.CourseId, cancellationToken);
        if (used + size > options.QuotaBytes)
        {
            return UploadCourseMaterialResult.QuotaExceeded(new MaterialQuota(options.QuotaBytes, used));
        }

        var now = timeProvider.GetUtcNow();
        var id = Guid.CreateVersion7(now);
        var key = StorageKeys.CourseMaterial(request.CourseId, id);
        var material = CourseMaterial.Create(
            id,
            request.CourseId,
            request.Title,
            request.Description,
            fileName,
            FileTypeDetector.ContentTypeFor(FileTypeDetector.GetExtension(fileName))!,
            size,
            key,
            currentUser.UserId!.Value,
            now);

        request.Content.Position = 0;
        await storage.PutAsync(key, request.Content, material.ContentType, cancellationToken);

        bool reserved;
        try
        {
            reserved = await unitOfWork.ExecuteInTransactionAsync(
                async ct =>
                {
                    if (!await materials.ReserveQuotaAsync(request.CourseId, size, options.QuotaBytes, ct))
                    {
                        return false;
                    }

                    await materials.AddAsync(material, ct);
                    jobScheduler.Enqueue(new ScanCourseMaterialJob(material.Id));
                    await unitOfWork.SaveChangesAsync(ct);
                    return true;
                },
                cancellationToken);
        }
        catch
        {
            await DeleteStoredObjectAsync(key);
            throw;
        }

        if (!reserved)
        {
            await DeleteStoredObjectAsync(key);
            used = await materials.GetUsageBytesAsync(request.CourseId, CancellationToken.None);
            return UploadCourseMaterialResult.QuotaExceeded(new MaterialQuota(options.QuotaBytes, used));
        }

        logger.LogInformation(
            "Material {MaterialId} ({SizeBytes} bytes) was uploaded to course {CourseId} and waits for its scan.",
            material.Id,
            material.SizeBytes,
            material.CourseId);

        return UploadCourseMaterialResult.Success(material);
    }

    // Best effort: an object left behind costs storage, not quota, and no one can reach it (research R5).
    private async Task DeleteStoredObjectAsync(string key)
    {
        try
        {
            await storage.DeleteAsync(key, CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "A stored object of a refused upload could not be deleted.");
        }
    }
}

using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace EducationPlatform.Application.Courses.Materials.Jobs;

/// <summary>
/// Scans a <c>Pending</c> material and marks it <c>Clean</c> or <c>Infected</c> (research R6).
/// Idempotent: a missing or already scanned material is left alone. When the scanner can't be reached it
/// throws, so the job retries and the material stays <c>Pending</c> and hidden (US1 AC6, fail-closed).
/// </summary>
public sealed class ScanCourseMaterialJobHandler(
    ICourseMaterialRepository materials,
    ICourseRepository courses,
    IFileStorage storage,
    IMalwareScanner scanner,
    IJobScheduler jobScheduler,
    ICourseContentNotifier notifier,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILogger<ScanCourseMaterialJobHandler> logger) : IJobHandler<ScanCourseMaterialJob>
{
    public async Task HandleAsync(ScanCourseMaterialJob job, CancellationToken cancellationToken)
    {
        var material = await materials.GetByIdAsync(job.MaterialId, cancellationToken);
        if (material is null || material.ScanStatus != ScanStatus.Pending)
        {
            return;
        }

        var course = await courses.GetByIdAsync(material.CourseId, cancellationToken);
        if (course is null)
        {
            return;
        }

        ScanResult result;
        await using (var content = await storage.OpenReadAsync(material.StorageKey, cancellationToken))
        {
            result = await scanner.ScanAsync(content, cancellationToken);
        }

        var now = timeProvider.GetUtcNow();
        if (result.IsClean)
        {
            material.MarkClean(now);
            await notifier.MaterialAddedAsync(course, material, cancellationToken);
        }
        else
        {
            material.MarkInfected(now);
            jobScheduler.Enqueue(new DeleteStoredFileJob(material.StorageKey));
            await notifier.MaterialRejectedAsync(course, material, cancellationToken);

            // The signature goes to the log only, never to users (research R6).
            logger.LogWarning(
                "Material {MaterialId} in course {CourseId} is infected ({Signature}); its file will be deleted.",
                material.Id,
                material.CourseId,
                result.Signature);
        }

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            // The material was deleted while it was scanned; its delete already removes the file.
            logger.LogInformation("Material {MaterialId} was removed during its scan.", material.Id);
        }
    }
}

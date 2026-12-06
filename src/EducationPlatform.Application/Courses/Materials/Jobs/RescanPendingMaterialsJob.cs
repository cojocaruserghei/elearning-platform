using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.Courses.Interfaces;
using Microsoft.Extensions.Logging;

namespace EducationPlatform.Application.Courses.Materials.Jobs;

/// <summary>
/// Every 10 minutes, schedules a scan for each material still <c>Pending</c> after 10 minutes: a crash
/// between the commit and the hand-off to Hangfire, or a scan that used up its retries (research R6,
/// Edge Cases). Materials still Pending after 24 hours are logged as errors.
/// </summary>
public sealed class RescanPendingMaterialsJob(
    ICourseMaterialRepository materials,
    IJobScheduler jobScheduler,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILogger<RescanPendingMaterialsJob> logger) : IRecurringJob
{
    public const string RecurringJobId = "materials.rescan-pending";
    public const string Cron = "*/10 * * * *";
    public const int BatchSize = 100;

    public static readonly TimeSpan PendingAfter = TimeSpan.FromMinutes(10);
    public static readonly TimeSpan StuckAfter = TimeSpan.FromHours(24);

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var pending = await materials.ListPendingOlderThanAsync(now - PendingAfter, BatchSize, cancellationToken);

        foreach (var material in pending)
        {
            jobScheduler.Enqueue(new ScanCourseMaterialJob(material.Id));

            if (material.UploadedAt <= now - StuckAfter)
            {
                logger.LogError(
                    "Material {MaterialId} in course {CourseId} has waited for its scan since {UploadedAt}.",
                    material.Id,
                    material.CourseId,
                    material.UploadedAt);
            }
        }

        // The scheduler hands jobs to Hangfire when the unit of work saves (015), even with no changes.
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

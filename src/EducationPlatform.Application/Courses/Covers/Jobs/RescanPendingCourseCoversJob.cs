using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.Courses.Interfaces;
using Microsoft.Extensions.Logging;

namespace EducationPlatform.Application.Courses.Covers.Jobs;

/// <summary>
/// Every 15 minutes, re-schedules <see cref="ProcessCourseCoverJob"/> for each cover upload still Scanning
/// after <see cref="CourseCoverOptions.PendingRescanAfterMinutes"/>: a crash before the hand-off to Hangfire
/// or a job that used up its retries while ClamAV was down (019 research R1).
/// </summary>
public sealed class RescanPendingCourseCoversJob(
    ICourseRepository courses,
    IJobScheduler jobScheduler,
    IUnitOfWork unitOfWork,
    CourseCoverOptions options,
    TimeProvider timeProvider,
    ILogger<RescanPendingCourseCoversJob> logger) : IRecurringJob
{
    public const string RecurringJobId = "courses.rescan-pending-covers";
    public const string Cron = "*/15 * * * *";
    public const int BatchSize = 100;

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var olderThan = timeProvider.GetUtcNow() - TimeSpan.FromMinutes(options.PendingRescanAfterMinutes);
        var stale = await courses.GetStalePendingCoverUploadsAsync(olderThan, BatchSize, cancellationToken);

        foreach (var upload in stale)
        {
            jobScheduler.Enqueue(new ProcessCourseCoverJob(upload.CourseId, upload.UploadId));
        }

        if (stale.Count > 0)
        {
            logger.LogInformation("Re-scheduled {Count} pending course cover uploads.", stale.Count);
        }

        // The scheduler hands jobs to Hangfire when the unit of work saves.
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

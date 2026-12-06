using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.Profiles.Interfaces;
using EducationPlatform.Application.Profiles.Services;
using Microsoft.Extensions.Logging;

namespace EducationPlatform.Application.Profiles.Jobs;

/// <summary>
/// Every 15 minutes, re-schedules <see cref="ProcessAvatarUploadJob"/> for each avatar still Pending after
/// <see cref="ProfileOptions.PendingRescanAfterMinutes"/>: a crash before the hand-off to Hangfire or a job
/// that used up its retries while ClamAV was down (014 research R3). The upload time comes from the
/// version 7 upload ID in the pending key.
/// </summary>
public sealed class RescanPendingAvatarsJob(
    IUserProfileStore profiles,
    IJobScheduler jobScheduler,
    IUnitOfWork unitOfWork,
    ProfileOptions options,
    TimeProvider timeProvider,
    ILogger<RescanPendingAvatarsJob> logger) : IRecurringJob
{
    public const string RecurringJobId = "profiles.rescan-pending-avatars";
    public const string Cron = "*/15 * * * *";
    public const int BatchSize = 100;

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var threshold = timeProvider.GetUtcNow() - TimeSpan.FromMinutes(options.PendingRescanAfterMinutes);
        var pending = await profiles.ListPendingAsync(BatchSize, cancellationToken);
        var count = 0;

        foreach (var state in pending)
        {
            if (TryGetUploadId(state.PendingAvatarKey, out var uploadId) && UploadedAt(uploadId) <= threshold)
            {
                jobScheduler.Enqueue(new ProcessAvatarUploadJob(state.UserId, uploadId));
                count++;
            }
        }

        if (count > 0)
        {
            logger.LogInformation("Re-scheduled {Count} pending avatar uploads.", count);
        }

        // The scheduler hands jobs to Hangfire when the unit of work saves.
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Reads the upload ID from <c>users/{userId}/avatars/{uploadId}/original</c>.</summary>
    public static bool TryGetUploadId(string? pendingKey, out Guid uploadId)
    {
        uploadId = Guid.Empty;
        var parts = pendingKey?.Split('/');
        return parts is { Length: 5 } && parts[4] == "original" && Guid.TryParse(parts[3], out uploadId);
    }

    /// <summary>The creation time a version 7 GUID carries in its first 48 bits.</summary>
    public static DateTimeOffset UploadedAt(Guid uploadId)
    {
        var bytes = uploadId.ToByteArray(bigEndian: true);
        long milliseconds = 0;
        for (var i = 0; i < 6; i++)
        {
            milliseconds = (milliseconds << 8) | bytes[i];
        }

        return DateTimeOffset.FromUnixTimeMilliseconds(milliseconds);
    }
}

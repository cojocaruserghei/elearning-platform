using EducationPlatform.Application.Common.Storage;
using EducationPlatform.Application.Profiles.Jobs;
using EducationPlatform.Application.Profiles.Services;
using EducationPlatform.Domain.Enums;
using EducationPlatform.UnitTests.Application.Notifications;
using Microsoft.Extensions.Logging.Abstractions;

namespace EducationPlatform.UnitTests.Application.Profiles;

/// <summary>014 research R3: the sweep for uploads stuck in Pending.</summary>
public sealed class RescanPendingAvatarsJobTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeUserProfileStore profiles = new();
    private readonly RecordingJobScheduler jobs = new();
    private readonly CountingUnitOfWork unitOfWork = new();

    [Fact]
    public async Task ReEnqueues_UploadsPendingLongerThanTheThreshold_Only()
    {
        var stale = Pending(Now.AddMinutes(-11));
        Pending(Now.AddMinutes(-5));
        profiles.Add();

        await new RescanPendingAvatarsJob(
                profiles,
                jobs,
                unitOfWork,
                new ProfileOptions { PendingRescanAfterMinutes = 10 },
                new TestClock(Now),
                NullLogger<RescanPendingAvatarsJob>.Instance)
            .RunAsync(CancellationToken.None);

        Assert.Equal([stale], jobs.Enqueued);
        Assert.Equal(1, unitOfWork.Saves);
    }

    [Fact]
    public void UploadedAt_ReadsTheVersion7Timestamp()
    {
        var at = new DateTimeOffset(2026, 12, 6, 9, 30, 15, 123, TimeSpan.Zero);

        Assert.Equal(at, RescanPendingAvatarsJob.UploadedAt(Guid.CreateVersion7(at)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("users/a/avatars/b.webp")]
    [InlineData("users/a/avatars/not-a-guid/original")]
    public void TryGetUploadId_RefusesOtherKeys(string? key) =>
        Assert.False(RescanPendingAvatarsJob.TryGetUploadId(key, out _));

    private ProcessAvatarUploadJob Pending(DateTimeOffset uploadedAt)
    {
        var user = profiles.Add();
        var uploadId = Guid.CreateVersion7(uploadedAt);
        user.PendingAvatarKey = StorageKeys.AvatarOriginal(user.Id, uploadId);
        user.AvatarStatus = AvatarScanStatus.Pending;
        return new ProcessAvatarUploadJob(user.Id, uploadId);
    }
}

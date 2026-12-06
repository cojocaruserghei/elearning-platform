using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Storage;
using EducationPlatform.Application.Courses.Materials.Jobs;
using EducationPlatform.Application.Profiles.Interfaces;
using EducationPlatform.Application.Profiles.Jobs;
using EducationPlatform.Application.Profiles.Services;
using EducationPlatform.Domain.Enums;
using EducationPlatform.UnitTests.Application.Courses.Materials;
using EducationPlatform.UnitTests.Application.Notifications;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EducationPlatform.UnitTests.Application.Profiles;

/// <summary>014 US1 AC3, research R3.</summary>
public sealed class ProcessAvatarUploadJobHandlerTests
{
    private static readonly byte[] Webp = [1, 2, 3];

    private readonly FakeUserProfileStore profiles = new();
    private readonly Mock<IFileStorage> storage = new();
    private readonly Mock<IMalwareScanner> scanner = new();
    private readonly Mock<IAvatarImageProcessor> processor = new();
    private readonly RecordingJobScheduler jobs = new();
    private readonly CountingUnitOfWork unitOfWork = new();
    private readonly StoredProfile user;
    private readonly Guid uploadId = Guid.CreateVersion7();
    private readonly string originalKey;
    private readonly string avatarKey;

    public ProcessAvatarUploadJobHandlerTests()
    {
        user = profiles.Add();
        originalKey = StorageKeys.AvatarOriginal(user.Id, uploadId);
        avatarKey = StorageKeys.Avatar(user.Id, uploadId);
        user.AvatarKey = "users/old/avatars/old.webp";
        user.PendingAvatarKey = originalKey;
        user.AvatarStatus = AvatarScanStatus.Pending;

        storage
            .Setup(x => x.OpenReadAsync(originalKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new MemoryStream(FileSamples.Png()));
        scanner.Setup(x => x.ScanAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>())).ReturnsAsync(ScanResult.Clean);
        processor
            .Setup(x => x.ProcessAsync(It.IsAny<Stream>(), AvatarImageKind.Png, It.IsAny<CancellationToken>()))
            .ReturnsAsync(AvatarImageResult.Success(Webp));
    }

    [Fact]
    public async Task Clean_StoresTheWebp_SwapsItIn_AndDeletesTheOldFiles()
    {
        await Handle();

        storage.Verify(x => x.PutAsync(avatarKey, It.IsAny<Stream>(), "image/webp", It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(avatarKey, user.AvatarKey);
        Assert.Null(user.PendingAvatarKey);
        Assert.Equal(AvatarScanStatus.Clean, user.AvatarStatus);
        Assert.Equal(1, unitOfWork.Saves);
        storage.Verify(x => x.DeleteAsync(originalKey, It.IsAny<CancellationToken>()), Times.Once);
        storage.Verify(x => x.DeleteAsync("users/old/avatars/old.webp", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task StaleUpload_DeletesItsOriginal_AndStops()
    {
        user.PendingAvatarKey = "users/x/avatars/newer/original";

        await Handle();

        storage.Verify(x => x.DeleteAsync(originalKey, It.IsAny<CancellationToken>()), Times.Once);
        scanner.VerifyNoOtherCalls();
        Assert.Equal(0, unitOfWork.Saves);
    }

    [Fact]
    public async Task ScannerDown_Throws_AndTheUploadStaysPending()
    {
        scanner
            .Setup(x => x.ScanAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new MalwareScannerUnavailableException("down"));

        await Assert.ThrowsAsync<MalwareScannerUnavailableException>(Handle);

        Assert.Equal(AvatarScanStatus.Pending, user.AvatarStatus);
        Assert.Equal("users/old/avatars/old.webp", user.AvatarKey);
        storage.Verify(x => x.DeleteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Infected_IsRejected_TheOldAvatarStays_AndTheOriginalIsDeleted()
    {
        scanner
            .Setup(x => x.ScanAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ScanResult.Infected("Win.Test.EICAR_HDB-1"));

        await Handle();

        AssertRejected();
        processor.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(AvatarImageRejection.Unreadable)]
    [InlineData(AvatarImageRejection.FormatMismatch)]
    [InlineData(AvatarImageRejection.TooLarge)]
    public async Task ProcessorRejection_IsRejected(AvatarImageRejection rejection)
    {
        processor
            .Setup(x => x.ProcessAsync(It.IsAny<Stream>(), It.IsAny<AvatarImageKind>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(AvatarImageResult.Rejected(rejection));

        await Handle();

        AssertRejected();
    }

    [Fact]
    public async Task MissingOriginal_IsRejected()
    {
        storage
            .Setup(x => x.OpenReadAsync(originalKey, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new FileNotFoundException());

        await Handle();

        AssertRejected();
    }

    [Fact]
    public async Task ReplacedDuringProcessing_DeletesTheNewFile()
    {
        // A newer upload replaces the pending key while the image is processed.
        processor
            .Setup(x => x.ProcessAsync(It.IsAny<Stream>(), AvatarImageKind.Png, It.IsAny<CancellationToken>()))
            .Callback(() => user.PendingAvatarKey = "users/x/avatars/newer/original")
            .ReturnsAsync(AvatarImageResult.Success(Webp));

        await Handle();

        storage.Verify(x => x.DeleteAsync(avatarKey, It.IsAny<CancellationToken>()), Times.Once);
        storage.Verify(x => x.DeleteAsync(originalKey, It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal("users/old/avatars/old.webp", user.AvatarKey);
        Assert.Equal("users/x/avatars/newer/original", user.PendingAvatarKey);
    }

    [Fact]
    public async Task ConcurrencyConflictOnComplete_DeletesTheNewFile()
    {
        unitOfWork.FailNext();
        unitOfWork.OnDiscard = () =>
        {
            user.AvatarKey = "users/old/avatars/old.webp";
            user.PendingAvatarKey = originalKey;
            user.AvatarStatus = AvatarScanStatus.Pending;
        };

        await Handle();

        storage.Verify(x => x.DeleteAsync(avatarKey, It.IsAny<CancellationToken>()), Times.Once);
        storage.Verify(x => x.DeleteAsync("users/old/avatars/old.webp", It.IsAny<CancellationToken>()), Times.Never);
        Assert.Equal(1, unitOfWork.Discards);
    }

    private void AssertRejected()
    {
        Assert.Equal(AvatarScanStatus.Rejected, user.AvatarStatus);
        Assert.Null(user.PendingAvatarKey);
        Assert.Equal("users/old/avatars/old.webp", user.AvatarKey);
        Assert.Contains(new DeleteStoredFileJob(originalKey), jobs.Enqueued);
        storage.Verify(x => x.PutAsync(It.IsAny<string>(), It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private Task Handle() =>
        new ProcessAvatarUploadJobHandler(
                profiles,
                storage.Object,
                scanner.Object,
                processor.Object,
                jobs,
                unitOfWork,
                new ProfileOptions(),
                NullLogger<ProcessAvatarUploadJobHandler>.Instance)
            .HandleAsync(new ProcessAvatarUploadJob(user.Id, uploadId), CancellationToken.None);
}

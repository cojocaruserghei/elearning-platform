using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Storage;
using EducationPlatform.Application.Courses.Materials.Jobs;
using EducationPlatform.Application.Profiles.Jobs;
using EducationPlatform.Application.Profiles.Services;
using EducationPlatform.Application.Profiles.UseCases.Commands.UploadMyAvatar;
using EducationPlatform.Domain.Enums;
using EducationPlatform.UnitTests.Application.Courses.Materials;
using EducationPlatform.UnitTests.Application.Identity;
using EducationPlatform.UnitTests.Application.Notifications;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EducationPlatform.UnitTests.Application.Profiles;

/// <summary>014 US1 AC3, FR-006, research R2.</summary>
public sealed class UploadMyAvatarCommandHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeUserProfileStore profiles = new();
    private readonly Mock<IFileStorage> storage = new();
    private readonly RecordingJobScheduler jobs = new();
    private readonly CountingUnitOfWork unitOfWork = new();
    private readonly List<string> stored = [];

    public UploadMyAvatarCommandHandlerTests() =>
        storage
            .Setup(x => x.PutAsync(It.IsAny<string>(), It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<string, Stream, string, CancellationToken>((key, _, _, _) => stored.Add(key))
            .Returns(Task.CompletedTask);

    [Fact]
    public async Task Success_StoresTheOriginal_MarksPending_AndEnqueuesTheJob()
    {
        var user = profiles.Add();

        var result = await Handle(user.Id, "me.png", FileSamples.Png());

        Assert.True(result.Succeeded);
        Assert.Equal(AvatarScanStatus.Pending, result.AvatarStatus);
        var job = Assert.IsType<ProcessAvatarUploadJob>(Assert.Single(jobs.Enqueued));
        Assert.Equal(user.Id, job.UserId);
        var key = StorageKeys.AvatarOriginal(user.Id, job.UploadId);
        Assert.Equal([key], stored);
        storage.Verify(x => x.PutAsync(key, It.IsAny<Stream>(), "image/png", It.IsAny<CancellationToken>()));
        Assert.Equal(key, user.PendingAvatarKey);
        Assert.Equal(AvatarScanStatus.Pending, user.AvatarStatus);
        Assert.Equal(1, unitOfWork.Saves);
    }

    [Fact]
    public async Task UploadWhilePending_QueuesTheOlderOriginalForDeletion()
    {
        var user = profiles.Add();
        user.AvatarKey = "users/x/avatars/old.webp";
        user.PendingAvatarKey = "users/x/avatars/older/original";
        user.AvatarStatus = AvatarScanStatus.Pending;

        await Handle(user.Id, "me.jpg", FileSamples.Jpeg());

        Assert.Contains(new DeleteStoredFileJob("users/x/avatars/older/original"), jobs.Enqueued);
        Assert.DoesNotContain(new DeleteStoredFileJob("users/x/avatars/old.webp"), jobs.Enqueued);
        Assert.Equal("users/x/avatars/old.webp", user.AvatarKey);
    }

    [Fact]
    public async Task TooLarge_IsRefused_AndNothingIsStored()
    {
        var user = profiles.Add();
        var content = new byte[2 * 1024 * 1024 + 1];
        FileSamples.Png().CopyTo(content, 0);

        var result = await Handle(user.Id, "me.png", content);

        Assert.Equal(UploadMyAvatarError.TooLarge, result.Error);
        AssertNothingHappened(user);
    }

    [Theory]
    [InlineData("me.png", "", UploadMyAvatarError.EmptyFile)]
    [InlineData("me.gif", "GIF89a....", UploadMyAvatarError.TypeNotAllowed)]
    [InlineData("me.png", "just some text", UploadMyAvatarError.ContentMismatch)]
    public async Task BadFiles_AreRefused(string fileName, string text, UploadMyAvatarError error)
    {
        var user = profiles.Add();

        var result = await Handle(user.Id, fileName, System.Text.Encoding.ASCII.GetBytes(text));

        Assert.Equal(error, result.Error);
        AssertNothingHappened(user);
    }

    [Fact]
    public async Task MissingUser_IsNotFound_AndTheStoredFileIsDeleted()
    {
        var result = await Handle(Guid.NewGuid(), "me.png", FileSamples.Png());

        Assert.Equal(UploadMyAvatarError.NotFound, result.Error);
        storage.Verify(x => x.DeleteAsync(Assert.Single(stored), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Empty(jobs.Enqueued);
    }

    [Fact]
    public async Task FailedSave_DeletesTheStoredOriginal()
    {
        var user = profiles.Add();
        unitOfWork.Failures.Enqueue(new InvalidOperationException("database down"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => Handle(user.Id, "me.png", FileSamples.Png()));

        storage.Verify(x => x.DeleteAsync(Assert.Single(stored), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task OneConcurrentChange_IsRetried()
    {
        var user = profiles.Add();
        unitOfWork.FailNext();

        var result = await Handle(user.Id, "me.png", FileSamples.Png());

        Assert.True(result.Succeeded);
        Assert.Equal(1, unitOfWork.Discards);
        storage.Verify(x => x.DeleteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private void AssertNothingHappened(StoredProfile user)
    {
        Assert.Empty(stored);
        Assert.Empty(jobs.Enqueued);
        Assert.Null(user.PendingAvatarKey);
        Assert.Equal(0, unitOfWork.Saves);
    }

    private Task<UploadMyAvatarResult> Handle(Guid userId, string fileName, byte[] content)
    {
        var stream = new MemoryStream(content);
        return new UploadMyAvatarCommandHandler(
                IdentityTestData.CurrentUser(userId, "Student").Object,
                profiles,
                storage.Object,
                jobs,
                unitOfWork,
                new ProfileOptions(),
                new TestClock(Now),
                NullLogger<UploadMyAvatarCommandHandler>.Instance)
            .Handle(new UploadMyAvatarCommand(fileName, stream, stream.Length), CancellationToken.None);
    }
}

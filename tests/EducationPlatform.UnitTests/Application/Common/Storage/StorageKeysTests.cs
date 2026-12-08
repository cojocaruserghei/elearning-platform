using EducationPlatform.Application.Common.Storage;
using EducationPlatform.Domain.Entities;

namespace EducationPlatform.UnitTests.Application.Common.Storage;

public sealed class StorageKeysTests
{
    [Fact]
    public void RecordingPrefix_HasTheFolderFormat()
    {
        var courseId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var sessionId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var recordingId = Guid.Parse("33333333-3333-3333-3333-333333333333");

        var prefix = StorageKeys.RecordingPrefix(courseId, sessionId, recordingId);

        Assert.Equal(
            "recordings/11111111-1111-1111-1111-111111111111/22222222-2222-2222-2222-222222222222/" +
            "33333333-3333-3333-3333-333333333333/",
            prefix);
    }

    [Fact]
    public void RecordingPrefix_EndsWithSlashAndFitsTheEntity()
    {
        var prefix = StorageKeys.RecordingPrefix(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        Assert.EndsWith("/", prefix);
        Assert.True(prefix.Length <= SessionRecording.MaxStorageKeyPrefixLength);
    }

    [Fact]
    public void RecordingPrefix_DiffersPerRecording()
    {
        var courseId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();

        Assert.NotEqual(
            StorageKeys.RecordingPrefix(courseId, sessionId, Guid.NewGuid()),
            StorageKeys.RecordingPrefix(courseId, sessionId, Guid.NewGuid()));
    }

    [Fact]
    public void AvatarKeys_HaveTheFolderFormat_AndFitTheColumn()
    {
        var userId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var uploadId = Guid.Parse("22222222-2222-2222-2222-222222222222");

        var original = StorageKeys.AvatarOriginal(userId, uploadId);
        var avatar = StorageKeys.Avatar(userId, uploadId);

        Assert.Equal(
            "users/11111111-1111-1111-1111-111111111111/avatars/22222222-2222-2222-2222-222222222222/original",
            original);
        Assert.Equal(
            "users/11111111-1111-1111-1111-111111111111/avatars/22222222-2222-2222-2222-222222222222.webp",
            avatar);
        Assert.True(original.Length <= EducationPlatform.Application.Profiles.ProfileRules.MaxAvatarKeyLength);
    }

    [Fact]
    public void AvatarKeys_RefuseEmptyIds()
    {
        Assert.Throws<ArgumentException>(() => StorageKeys.Avatar(Guid.Empty, Guid.NewGuid()));
        Assert.Throws<ArgumentException>(() => StorageKeys.AvatarOriginal(Guid.NewGuid(), Guid.Empty));
    }

    [Fact]
    public void CourseCoverKeys_HaveTheFolderFormat()
    {
        var courseId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var coverId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        const string folder =
            "courses/11111111-1111-1111-1111-111111111111/covers/22222222-2222-2222-2222-222222222222/";

        Assert.Equal(folder + "original", StorageKeys.CourseCoverOriginal(courseId, coverId));
        Assert.Equal(folder + "card.webp", StorageKeys.CourseCover(courseId, coverId, CourseCoverSize.Card));
        Assert.Equal(folder + "banner.webp", StorageKeys.CourseCover(courseId, coverId, CourseCoverSize.Banner));
        Assert.Equal(folder, StorageKeys.CourseCoverPrefix(courseId, coverId));
        Assert.Equal(
            "courses/11111111-1111-1111-1111-111111111111/covers/",
            StorageKeys.CourseCoversPrefix(courseId));
    }

    [Fact]
    public void CourseCoverKeys_RefuseEmptyIds()
    {
        Assert.Throws<ArgumentException>(() => StorageKeys.CourseCoversPrefix(Guid.Empty));
        Assert.Throws<ArgumentException>(() => StorageKeys.CourseCoverOriginal(Guid.NewGuid(), Guid.Empty));
        Assert.Throws<ArgumentException>(
            () => StorageKeys.CourseCover(Guid.Empty, Guid.NewGuid(), CourseCoverSize.Card));
    }
}

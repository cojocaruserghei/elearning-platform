using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.Common.Storage;
using EducationPlatform.Application.Courses.Covers.Interfaces;
using EducationPlatform.Application.Courses.Covers.Jobs;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Materials.Jobs;
using EducationPlatform.Application.Profiles.Services;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.UnitTests.Application.CourseInvitations;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EducationPlatform.UnitTests.Application.Courses.Covers;

public sealed class ProcessCourseCoverJobHandlerTests
{
    private readonly Mock<ICourseRepository> courses = new();
    private readonly Mock<IFileStorage> storage = new();
    private readonly Mock<IMalwareScanner> scanner = new();
    private readonly Mock<ICourseCoverImageProcessor> processor = new();
    private readonly Mock<IJobScheduler> jobs = new();
    private readonly Mock<IUnitOfWork> unitOfWork = new();
    private readonly List<string> stored = [];
    private readonly Course course;
    private readonly Guid uploadId = Guid.NewGuid();
    private readonly Guid previousCover = Guid.NewGuid();

    public ProcessCourseCoverJobHandlerTests()
    {
        course = CoverTestKit.WithCover(CoverTestKit.NewCourse(Guid.NewGuid()), previousCover);
        course.StartCoverUpload(uploadId, CoverTestKit.Crop, CoverTestKit.Now);
        courses.Setup(x => x.GetByIdAsync(course.Id, It.IsAny<CancellationToken>())).ReturnsAsync(course);

        storage
            .Setup(x => x.OpenReadAsync(OriginalKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => CoverTestKit.JpegBytes());
        storage
            .Setup(x => x.PutAsync(It.IsAny<string>(), It.IsAny<Stream>(), "image/webp", It.IsAny<CancellationToken>()))
            .Callback<string, Stream, string, CancellationToken>((key, _, _, _) => stored.Add(key))
            .Returns(Task.CompletedTask);
        scanner
            .Setup(x => x.ScanAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ScanResult(true, null));
        processor
            .Setup(x => x.ProcessAsync(It.IsAny<Stream>(), AvatarImageKind.Jpeg, CoverTestKit.Crop, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CourseCoverImageResult.Success([1], [2]));
    }

    private string OriginalKey => StorageKeys.CourseCoverOriginal(course.Id, uploadId);

    private string CardKey => StorageKeys.CourseCover(course.Id, uploadId, CourseCoverSize.Card);

    private string BannerKey => StorageKeys.CourseCover(course.Id, uploadId, CourseCoverSize.Banner);

    private Task RunAsync() =>
        new ProcessCourseCoverJobHandler(
                courses.Object,
                storage.Object,
                scanner.Object,
                processor.Object,
                jobs.Object,
                unitOfWork.Object,
                new TestClock(CoverTestKit.Now),
                NullLogger<ProcessCourseCoverJobHandler>.Instance)
            .HandleAsync(new ProcessCourseCoverJob(course.Id, uploadId), CancellationToken.None);

    [Fact]
    public async Task A_clean_picture_becomes_the_cover()
    {
        await RunAsync();

        Assert.Equal([CardKey, BannerKey], stored);
        Assert.Equal(uploadId, course.CoverId);
        Assert.Null(course.CoverUploadStatus);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        storage.Verify(x => x.DeleteAsync(OriginalKey, It.IsAny<CancellationToken>()), Times.Once);
        jobs.Verify(
            x => x.Enqueue(new DeleteStoredFolderJob(StorageKeys.CourseCoverPrefix(course.Id, previousCover))),
            Times.Once);
    }

    [Fact]
    public async Task An_infected_picture_is_rejected()
    {
        scanner
            .Setup(x => x.ScanAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ScanResult(false, "Eicar-Test-Signature"));

        await RunAsync();

        AssertRejected();
    }

    [Theory]
    [InlineData(CourseCoverImageRejection.Unreadable)]
    [InlineData(CourseCoverImageRejection.FormatMismatch)]
    [InlineData(CourseCoverImageRejection.CropOutOfBounds)]
    [InlineData(CourseCoverImageRejection.TooLarge)]
    public async Task A_picture_the_processor_refuses_is_rejected(CourseCoverImageRejection rejection)
    {
        processor
            .Setup(x => x.ProcessAsync(It.IsAny<Stream>(), It.IsAny<AvatarImageKind>(), It.IsAny<CoverCropArea>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CourseCoverImageResult.Rejected(rejection));

        await RunAsync();

        AssertRejected();
    }

    [Fact]
    public async Task A_file_that_is_not_an_image_is_rejected_without_processing()
    {
        storage
            .Setup(x => x.OpenReadAsync(OriginalKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new MemoryStream("not an image"u8.ToArray()));

        await RunAsync();

        AssertRejected();
        processor.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task A_missing_original_is_rejected()
    {
        storage
            .Setup(x => x.OpenReadAsync(OriginalKey, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new FileNotFoundException());

        await RunAsync();

        AssertRejected();
    }

    [Fact]
    public async Task An_unreachable_scanner_throws_so_the_job_retries()
    {
        scanner
            .Setup(x => x.ScanAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IOException("ClamAV is down"));

        await Assert.ThrowsAsync<IOException>(RunAsync);

        Assert.Equal(previousCover, course.CoverId);
        Assert.Equal(CourseCoverUploadStatus.Scanning, course.CoverUploadStatus);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task A_stale_upload_only_has_its_original_deleted()
    {
        course.StartCoverUpload(Guid.NewGuid(), CoverTestKit.Crop, CoverTestKit.Now);

        await RunAsync();

        storage.Verify(x => x.DeleteAsync(OriginalKey, It.IsAny<CancellationToken>()), Times.Once);
        scanner.VerifyNoOtherCalls();
        Assert.Empty(stored);
        Assert.Equal(previousCover, course.CoverId);
    }

    [Fact]
    public async Task A_conflict_keeps_the_files_only_if_they_became_the_cover()
    {
        unitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConcurrencyConflictException(new InvalidOperationException()));
        var current = CoverTestKit.NewCourse(course.TeacherId);
        current.StartCoverUpload(Guid.NewGuid(), CoverTestKit.Crop, CoverTestKit.Now);
        courses
            .SetupSequence(x => x.GetByIdAsync(course.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course)
            .ReturnsAsync(current);

        await RunAsync();

        unitOfWork.Verify(x => x.DiscardChanges(), Times.Once);
        storage.Verify(x => x.DeleteAsync(CardKey, It.IsAny<CancellationToken>()), Times.Once);
        storage.Verify(x => x.DeleteAsync(BannerKey, It.IsAny<CancellationToken>()), Times.Once);
        storage.Verify(x => x.DeleteAsync(OriginalKey, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task A_conflict_after_the_swap_was_saved_keeps_the_files()
    {
        unitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConcurrencyConflictException(new InvalidOperationException()));
        var current = CoverTestKit.WithCover(CoverTestKit.NewCourse(course.TeacherId), uploadId);
        courses
            .SetupSequence(x => x.GetByIdAsync(course.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course)
            .ReturnsAsync(current);

        await RunAsync();

        storage.Verify(x => x.DeleteAsync(CardKey, It.IsAny<CancellationToken>()), Times.Never);
        storage.Verify(x => x.DeleteAsync(BannerKey, It.IsAny<CancellationToken>()), Times.Never);
        storage.Verify(x => x.DeleteAsync(OriginalKey, It.IsAny<CancellationToken>()), Times.Once);
    }

    private void AssertRejected()
    {
        Assert.Equal(CourseCoverUploadStatus.Rejected, course.CoverUploadStatus);
        Assert.Equal(previousCover, course.CoverId);
        Assert.Empty(stored);
        jobs.Verify(x => x.Enqueue(new DeleteStoredFileJob(OriginalKey)), Times.Once);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}

using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Materials.Jobs;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.UnitTests.Application.Notifications;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EducationPlatform.UnitTests.Application.Courses.Materials;

/// <summary>Spec 012 US1 AC4–AC6, research R6.</summary>
public sealed class ScanCourseMaterialJobHandlerTests
{
    private readonly ContentTestKit kit = new("Teacher");
    private readonly Mock<ICourseMaterialRepository> materials = new();
    private readonly Mock<IFileStorage> storage = new();
    private readonly Mock<IMalwareScanner> scanner = new();
    private readonly Mock<ICourseContentNotifier> notifier = new();
    private readonly RecordingJobScheduler jobs = new();
    private readonly Mock<IClassroomMessageRepository> classroomMessages = new();
    private readonly Mock<IClassroomNotifier> classroomNotifier = new();
    private readonly CourseMaterial material;

    public ScanCourseMaterialJobHandlerTests()
    {
        material = ContentTestKit.Material(kit.Course.Id, ScanStatus.Pending);
        materials.Setup(x => x.GetByIdAsync(material.Id, It.IsAny<CancellationToken>())).ReturnsAsync(material);
        storage
            .Setup(x => x.OpenReadAsync(material.StorageKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new MemoryStream(FileSamples.Pdf()));
        classroomMessages
            .Setup(x => x.GetOpenClassroomIdsSharingAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
    }

    // 017 research R4: the cards in open classrooms follow the scan.
    [Theory]
    [InlineData(true, "Clean")]
    [InlineData(false, "Infected")]
    public async Task Scanned_TellsEachOpenClassroomThatSharedIt(bool clean, string status)
    {
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        classroomMessages
            .Setup(x => x.GetOpenClassroomIdsSharingAsync(material.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync([first, second]);
        scanner
            .Setup(x => x.ScanAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(clean ? ScanResult.Clean : ScanResult.Infected("Win.Test.EICAR_HDB-1"));

        await Handle();

        classroomNotifier.Verify(x => x.SharedMaterialUpdatedAsync(first, material.Id, status, It.IsAny<CancellationToken>()), Times.Once);
        classroomNotifier.Verify(x => x.SharedMaterialUpdatedAsync(second, material.Id, status, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Scanned_NotSharedInAnyOpenClassroom_TellsNoClassroom()
    {
        scanner.Setup(x => x.ScanAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>())).ReturnsAsync(ScanResult.Clean);

        await Handle();

        classroomNotifier.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Scanned_HubUnavailable_StillSucceeds()
    {
        classroomMessages
            .Setup(x => x.GetOpenClassroomIdsSharingAsync(material.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync([Guid.NewGuid()]);
        classroomNotifier
            .Setup(x => x.SharedMaterialUpdatedAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Hub unavailable"));
        scanner.Setup(x => x.ScanAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>())).ReturnsAsync(ScanResult.Clean);

        await Handle();

        Assert.Equal(ScanStatus.Clean, material.ScanStatus);
        kit.VerifySaved();
    }

    [Fact]
    public async Task Clean_MarksClean_AndNotifiesStudents()
    {
        scanner.Setup(x => x.ScanAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>())).ReturnsAsync(ScanResult.Clean);

        await Handle();

        Assert.Equal(ScanStatus.Clean, material.ScanStatus);
        Assert.Equal(ContentTestKit.Now, material.ScannedAt);
        notifier.Verify(x => x.MaterialAddedAsync(kit.Course, material, It.IsAny<CancellationToken>()), Times.Once);
        notifier.Verify(x => x.MaterialRejectedAsync(It.IsAny<Course>(), It.IsAny<CourseMaterial>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.Empty(jobs.Enqueued);
        kit.VerifySaved();
    }

    [Fact]
    public async Task Infected_MarksInfected_DeletesTheFile_AndTellsTheUploader()
    {
        scanner
            .Setup(x => x.ScanAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ScanResult.Infected("Win.Test.EICAR_HDB-1"));

        await Handle();

        Assert.Equal(ScanStatus.Infected, material.ScanStatus);
        Assert.Equal(new DeleteStoredFileJob(material.StorageKey), Assert.Single(jobs.Enqueued));
        notifier.Verify(x => x.MaterialRejectedAsync(kit.Course, material, It.IsAny<CancellationToken>()), Times.Once);
        notifier.Verify(x => x.MaterialAddedAsync(It.IsAny<Course>(), It.IsAny<CourseMaterial>(), It.IsAny<CancellationToken>()), Times.Never);
        kit.VerifySaved();
    }

    [Fact]
    public async Task ScannerDown_Throws_AndTheMaterialStaysPending()
    {
        scanner
            .Setup(x => x.ScanAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new MalwareScannerUnavailableException("down"));

        await Assert.ThrowsAsync<MalwareScannerUnavailableException>(Handle);

        Assert.Equal(ScanStatus.Pending, material.ScanStatus);
        kit.VerifyNotSaved();
    }

    [Theory]
    [InlineData(ScanStatus.Clean)]
    [InlineData(ScanStatus.Infected)]
    public async Task AlreadyScanned_DoesNothing(ScanStatus status)
    {
        var scanned = ContentTestKit.Material(kit.Course.Id, status);
        materials.Setup(x => x.GetByIdAsync(scanned.Id, It.IsAny<CancellationToken>())).ReturnsAsync(scanned);

        await Handler().HandleAsync(new ScanCourseMaterialJob(scanned.Id), CancellationToken.None);

        scanner.Verify(x => x.ScanAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()), Times.Never);
        kit.VerifyNotSaved();
    }

    [Fact]
    public async Task Missing_DoesNothing()
    {
        await Handler().HandleAsync(new ScanCourseMaterialJob(Guid.NewGuid()), CancellationToken.None);

        scanner.Verify(x => x.ScanAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()), Times.Never);
        kit.VerifyNotSaved();
    }

    [Fact]
    public async Task DeletedDuringTheScan_IsIgnored()
    {
        scanner.Setup(x => x.ScanAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>())).ReturnsAsync(ScanResult.Clean);
        kit.UnitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConcurrencyConflictException(new InvalidOperationException()));

        await Handle();
    }

    private Task Handle() => Handler().HandleAsync(new ScanCourseMaterialJob(material.Id), CancellationToken.None);

    private ScanCourseMaterialJobHandler Handler() =>
        new(
            materials.Object,
            kit.Courses.Object,
            storage.Object,
            scanner.Object,
            jobs,
            notifier.Object,
            kit.UnitOfWork.Object,
            kit.Time,
            classroomMessages.Object,
            classroomNotifier.Object,
            NullLogger<ScanCourseMaterialJobHandler>.Instance);
}

using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Storage;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Materials;
using EducationPlatform.Application.Courses.Materials.Jobs;
using EducationPlatform.Application.Courses.Materials.UseCases.Commands.UploadCourseMaterial;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.UnitTests.Application.Notifications;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EducationPlatform.UnitTests.Application.Courses.Materials;

/// <summary>Spec 012 US1, research R5's order.</summary>
public sealed class UploadCourseMaterialCommandHandlerTests
{
    private readonly Mock<ICourseMaterialRepository> materials = new();
    private readonly Mock<IFileStorage> storage = new();
    private readonly RecordingJobScheduler jobs = new();
    private readonly MaterialOptions options = new() { QuotaBytes = 1000 };
    private ContentTestKit kit = new("Teacher");

    public UploadCourseMaterialCommandHandlerTests()
    {
        materials.Setup(x => x.GetUsageBytesAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(0);
        materials
            .Setup(x => x.ReserveQuotaAsync(It.IsAny<Guid>(), It.IsAny<long>(), It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
    }

    [Fact]
    public async Task Success_StoresUnderTheServerKey_AddsPendingRow_AndQueuesTheScan()
    {
        var result = await Handle(Command("Week 1.pdf", FileSamples.Pdf(), title: "Week 1"));

        Assert.True(result.Succeeded);
        var material = result.Material!;
        Assert.Equal(ScanStatus.Pending, material.ScanStatus);
        Assert.Equal(kit.UserId, material.UploadedById);
        Assert.Equal("application/pdf", material.ContentType);
        Assert.Equal(FileSamples.Pdf().Length, material.SizeBytes);
        Assert.Equal(StorageKeys.CourseMaterial(kit.Course.Id, material.Id), material.StorageKey);
        Assert.Equal(ContentTestKit.Now, material.UploadedAt);

        storage.Verify(x => x.PutAsync(material.StorageKey, It.IsAny<Stream>(), "application/pdf", It.IsAny<CancellationToken>()), Times.Once);
        materials.Verify(x => x.ReserveQuotaAsync(kit.Course.Id, material.SizeBytes, options.QuotaBytes, It.IsAny<CancellationToken>()), Times.Once);
        materials.Verify(x => x.AddAsync(material, It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(new ScanCourseMaterialJob(material.Id), Assert.Single(jobs.Enqueued));
        kit.VerifySaved();
    }

    [Fact]
    public async Task Success_StoresTheContentTypeFromTheExtension_NotTheBrowser()
    {
        var result = await Handle(Command("slides.pptx", FileSamples.Ooxml("ppt/")));

        Assert.Equal(
            "application/vnd.openxmlformats-officedocument.presentationml.presentation",
            result.Material!.ContentType);
    }

    [Fact]
    public async Task Success_PathInTheFileName_IsRemoved()
    {
        var result = await Handle(Command("../../secret/notes.pdf", FileSamples.Pdf()));

        Assert.Equal("notes.pdf", result.Material!.FileName);
    }

    [Theory]
    [InlineData("Teacher", false, UploadCourseMaterialError.NotFound)]
    [InlineData("Student", true, UploadCourseMaterialError.Forbidden)]
    public async Task NoChangeAccess_IsRefusedBeforeAnythingIsStored(
        string role,
        bool enrolled,
        UploadCourseMaterialError expected)
    {
        kit = new ContentTestKit(role, owner: false);
        if (enrolled)
        {
            kit.Enrolled();
        }

        var result = await Handle(Command("notes.pdf", FileSamples.Pdf()));

        Assert.Equal(expected, result.Error);
        VerifyNothingStored();
    }

    [Fact]
    public async Task ArchivedCourse_IsRefused()
    {
        kit = new ContentTestKit("Admin", archived: true);

        var result = await Handle(Command("notes.pdf", FileSamples.Pdf()));

        Assert.Equal(UploadCourseMaterialError.CourseArchived, result.Error);
        VerifyNothingStored();
    }

    [Fact]
    public async Task TooLarge_IsRefused()
    {
        var result = await Handle(Command("notes.pdf", FileSamples.Pdf()) with { Length = CourseMaterial.MaxSizeBytes + 1 });

        Assert.Equal(UploadCourseMaterialError.TooLarge, result.Error);
        VerifyNothingStored();
    }

    [Theory]
    [InlineData("notes.pdf", UploadCourseMaterialError.EmptyFile)]
    [InlineData("program.exe", UploadCourseMaterialError.ExtensionNotAllowed)]
    public async Task EmptyOrNotAllowed_IsRefused(string fileName, UploadCourseMaterialError expected)
    {
        var content = expected == UploadCourseMaterialError.EmptyFile ? [] : FileSamples.Exe();

        var result = await Handle(Command(fileName, content));

        Assert.Equal(expected, result.Error);
        VerifyNothingStored();
    }

    [Fact]
    public async Task RenamedExecutable_IsContentMismatch()
    {
        var result = await Handle(Command("notes.pdf", FileSamples.Exe()));

        Assert.Equal(UploadCourseMaterialError.ContentMismatch, result.Error);
        VerifyNothingStored();
    }

    [Fact]
    public async Task QuotaPreCheck_RefusesWithoutStoring()
    {
        materials.Setup(x => x.GetUsageBytesAsync(kit.Course.Id, It.IsAny<CancellationToken>())).ReturnsAsync(950);

        var result = await Handle(Command("notes.pdf", FileSamples.Pdf()));

        Assert.Equal(UploadCourseMaterialError.QuotaExceeded, result.Error);
        Assert.Equal(new MaterialQuota(1000, 950), result.Quota);
        Assert.Equal(50, result.Quota!.RemainingBytes);
        VerifyNothingStored();
    }

    [Fact]
    public async Task ReserveRefused_DeletesTheStoredObject_AndReportsTheQuota()
    {
        materials
            .Setup(x => x.ReserveQuotaAsync(kit.Course.Id, It.IsAny<long>(), It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        string? storedKey = null;
        storage
            .Setup(x => x.PutAsync(It.IsAny<string>(), It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<string, Stream, string, CancellationToken>((key, _, _, _) => storedKey = key)
            .Returns(Task.CompletedTask);

        var result = await Handle(Command("notes.pdf", FileSamples.Pdf()));

        Assert.Equal(UploadCourseMaterialError.QuotaExceeded, result.Error);
        Assert.NotNull(result.Quota);
        storage.Verify(x => x.DeleteAsync(storedKey!, It.IsAny<CancellationToken>()), Times.Once);
        materials.Verify(x => x.AddAsync(It.IsAny<CourseMaterial>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.Empty(jobs.Enqueued);
        kit.VerifyNotSaved();
    }

    [Fact]
    public async Task SaveFails_DeletesTheStoredObject_AndRethrows()
    {
        kit.UnitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("database down"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => Handle(Command("notes.pdf", FileSamples.Pdf())));

        storage.Verify(x => x.DeleteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    private void VerifyNothingStored()
    {
        storage.Verify(
            x => x.PutAsync(It.IsAny<string>(), It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
        kit.VerifyNotSaved();
    }

    private UploadCourseMaterialCommand Command(string fileName, byte[] content, string? title = null) =>
        new(kit.Course.Id, new MemoryStream(content), fileName, content.Length, title, null);

    private Task<UploadCourseMaterialResult> Handle(UploadCourseMaterialCommand command)
    {
        kit.UnitOfWork
            .Setup(x => x.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task<bool>>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<CancellationToken, Task<bool>>, CancellationToken>((work, ct) => work(ct));

        var handler = new UploadCourseMaterialCommandHandler(
            kit.CurrentUser.Object,
            kit.Access,
            materials.Object,
            storage.Object,
            jobs,
            kit.UnitOfWork.Object,
            options,
            kit.Time,
            NullLogger<UploadCourseMaterialCommandHandler>.Instance);

        return handler.Handle(command with { CourseId = kit.Course.Id }, CancellationToken.None);
    }
}

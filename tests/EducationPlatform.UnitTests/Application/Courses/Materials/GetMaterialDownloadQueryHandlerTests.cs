using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Materials;
using EducationPlatform.Application.Courses.Materials.UseCases.Queries.GetMaterialDownload;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.Courses.Materials;

/// <summary>Spec 012 US2, research R9: signed links for Clean materials only.</summary>
public sealed class GetMaterialDownloadQueryHandlerTests
{
    private readonly Mock<ICourseMaterialRepository> materials = new();
    private readonly Mock<IFileStorage> storage = new();
    private readonly SignedUrl link = new(new Uri("https://files.test/x?sig=1"), ContentTestKit.Now.AddMinutes(5));

    public GetMaterialDownloadQueryHandlerTests() =>
        storage
            .Setup(x => x.GetReadUrl(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<TimeSpan>()))
            .Returns(link);

    [Theory]
    [InlineData("Teacher", false)]
    [InlineData("Student", true)]
    public async Task CleanMaterial_ReturnsA5MinuteAttachmentLink(string role, bool enrolled)
    {
        var kit = new ContentTestKit(role);
        if (enrolled)
        {
            kit.Enrolled();
        }

        var material = Stored(kit, ScanStatus.Clean);

        var result = await Handle(kit, material.Id);

        Assert.True(result.Succeeded);
        Assert.Same(link, result.Link);
        storage.Verify(x => x.GetReadUrl(
            material.StorageKey,
            material.FileName,
            material.ContentType,
            TimeSpan.FromMinutes(5)), Times.Once);
        Assert.Equal(TimeSpan.FromMinutes(5), MaterialOptions.DownloadLifetime);
    }

    [Theory]
    [InlineData(ScanStatus.Pending)]
    [InlineData(ScanStatus.Infected)]
    public async Task NotCleanMaterial_StaffGetNotAvailable(ScanStatus status)
    {
        var kit = new ContentTestKit("Teacher");
        var material = Stored(kit, status);

        var result = await Handle(kit, material.Id);

        Assert.Equal(GetMaterialDownloadError.NotAvailable, result.Error);
        VerifyNoLink();
    }

    [Theory]
    [InlineData(ScanStatus.Pending)]
    [InlineData(ScanStatus.Infected)]
    public async Task NotCleanMaterial_StudentsGetNotFound(ScanStatus status)
    {
        var kit = new ContentTestKit("Student").Enrolled();
        var material = Stored(kit, status);

        var result = await Handle(kit, material.Id);

        Assert.Equal(GetMaterialDownloadError.NotFound, result.Error);
        VerifyNoLink();
    }

    [Fact]
    public async Task MissingMaterial_GetsNotFound()
    {
        var kit = new ContentTestKit("Teacher");

        var result = await Handle(kit, Guid.NewGuid());

        Assert.Equal(GetMaterialDownloadError.NotFound, result.Error);
        VerifyNoLink();
    }

    [Fact]
    public async Task WithdrawnStudent_GetsNotFound()
    {
        var kit = new ContentTestKit("Student").Enrolled(EnrollmentStatus.Withdrawn);
        var material = Stored(kit, ScanStatus.Clean);

        var result = await Handle(kit, material.Id);

        Assert.Equal(GetMaterialDownloadError.NotFound, result.Error);
        VerifyNoLink();
    }

    private CourseMaterial Stored(ContentTestKit kit, ScanStatus status)
    {
        var material = ContentTestKit.Material(kit.Course.Id, status);
        materials
            .Setup(x => x.GetByIdAsync(kit.Course.Id, material.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(material);
        return material;
    }

    private void VerifyNoLink() =>
        storage.Verify(
            x => x.GetReadUrl(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<TimeSpan>()),
            Times.Never);

    private Task<GetMaterialDownloadResult> Handle(ContentTestKit kit, Guid materialId) =>
        new GetMaterialDownloadQueryHandler(kit.Access, materials.Object, storage.Object)
            .Handle(new GetMaterialDownloadQuery(kit.Course.Id, materialId), CancellationToken.None);
}

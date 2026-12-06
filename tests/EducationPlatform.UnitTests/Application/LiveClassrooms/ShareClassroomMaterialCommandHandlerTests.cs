using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Access;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Application.LiveClassrooms.UseCases.Commands.ShareClassroomMaterial;
using EducationPlatform.Domain.Entities;
using Moq;

namespace EducationPlatform.UnitTests.Application.LiveClassrooms;

/// <summary>017 contracts/classroom-hub.md "ShareMaterial rules".</summary>
public sealed class ShareClassroomMaterialCommandHandlerTests
{
    private static readonly DateTimeOffset Now = ClassroomAccessFixture.Now;

    private readonly ClassroomAccessFixture fixture = new();
    private readonly Mock<ICourseMaterialRepository> materials = new();
    private readonly Mock<IUserProfileRepository> userProfiles = new();
    private readonly Mock<IClassroomMessageRepository> messages = new();
    private readonly Mock<IUnitOfWork> unitOfWork = new();
    private readonly Mock<TimeProvider> timeProvider = new();

    public ShareClassroomMaterialCommandHandlerTests()
    {
        fixture.AllowAsTeacher();
        timeProvider.Setup(p => p.GetUtcNow()).Returns(Now);
        userProfiles
            .Setup(r => r.GetDisplayNameAsync(fixture.TeacherId, It.IsAny<CancellationToken>()))
            .ReturnsAsync("Tina Teacher");
    }

    [Fact]
    public async Task Handle_CleanMaterial_SavesAndReturnsTheMessageWithItsCard()
    {
        var material = ArrangeMaterial(clean: true);
        ClassroomMessage? saved = null;
        messages
            .Setup(r => r.AddAsync(It.IsAny<ClassroomMessage>(), It.IsAny<CancellationToken>()))
            .Callback<ClassroomMessage, CancellationToken>((message, _) => saved = message);

        var result = await ShareAsync(material.Id, "  Read this  ");

        Assert.True(result.Succeeded);
        Assert.NotNull(saved);
        Assert.Equal(material.Id, saved.SharedMaterialId);
        Assert.Equal("Read this", saved.Content);
        Assert.Equal(fixture.TeacherId, result.Message!.SenderId);
        Assert.Equal("Tina Teacher", result.Message.SenderDisplayName);
        var card = Assert.IsType<EducationPlatform.Application.LiveClassrooms.DTO.SharedMaterialCard>(result.Message.SharedMaterial);
        Assert.Equal(material.Id, card.Id);
        Assert.Equal("notes.pdf", card.FileName);
        Assert.Equal("application/pdf", card.ContentType);
        Assert.Equal(2048, card.SizeBytes);
        Assert.Equal("Clean", card.ScanStatus);
        unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_OwnPendingUploadWithinTenMinutes_IsShared()
    {
        var material = ArrangeMaterial(clean: false, uploadedAt: Now.AddMinutes(-10));

        var result = await ShareAsync(material.Id, null);

        Assert.True(result.Succeeded);
        Assert.Equal(string.Empty, result.Message!.Content);
        Assert.Equal("Pending", result.Message.SharedMaterial!.ScanStatus);
    }

    [Fact]
    public async Task Handle_PendingUploadedOverTenMinutesAgo_IsNotReady()
    {
        var material = ArrangeMaterial(clean: false, uploadedAt: Now.AddMinutes(-11));

        await AssertFailsWith(ShareClassroomMaterialError.MaterialNotReady, material.Id);
    }

    [Fact]
    public async Task Handle_PendingUploadedBySomeoneElse_IsNotReady()
    {
        var material = ArrangeMaterial(clean: false, uploadedBy: Guid.NewGuid());

        await AssertFailsWith(ShareClassroomMaterialError.MaterialNotReady, material.Id);
    }

    [Fact]
    public async Task Handle_InfectedMaterial_IsRejected()
    {
        var material = ArrangeMaterial(clean: false);
        material.MarkInfected(Now);

        await AssertFailsWith(ShareClassroomMaterialError.MaterialRejected, material.Id);
    }

    [Fact]
    public async Task Handle_MissingMaterial_IsNotFound()
    {
        await AssertFailsWith(ShareClassroomMaterialError.MaterialNotFound, Guid.NewGuid());
    }

    [Fact]
    public async Task Handle_MaterialOfAnotherCourse_IsRefused()
    {
        var material = ArrangeMaterial(clean: true, courseId: Guid.NewGuid());

        await AssertFailsWith(ShareClassroomMaterialError.MaterialInOtherCourse, material.Id);
    }

    [Fact]
    public async Task Handle_Student_IsForbidden()
    {
        var material = ArrangeMaterial(clean: true);
        fixture.AllowAsStudent();

        await AssertFailsWith(ShareClassroomMaterialError.Forbidden, material.Id);
    }

    [Fact]
    public async Task Handle_AdminWhoIsNotTheCoursesTeacher_IsForbidden()
    {
        var material = ArrangeMaterial(clean: true);
        var adminId = Guid.NewGuid();
        fixture.Service
            .Setup(service => service.CheckAsync(fixture.Classroom.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ClassroomAccessResult.Success(
                new ClassroomAccess(fixture.Classroom, fixture.Session, fixture.Course, adminId, IsModerator: true)));

        await AssertFailsWith(ShareClassroomMaterialError.Forbidden, material.Id);
    }

    [Fact]
    public async Task Handle_ClosedClassroom_IsRefused()
    {
        var material = ArrangeMaterial(clean: true);
        fixture.Classroom.Close(Now);

        await AssertFailsWith(ShareClassroomMaterialError.ClassroomClosed, material.Id);
    }

    [Fact]
    public async Task Handle_TextOver2000Characters_IsTooLong()
    {
        var material = ArrangeMaterial(clean: true);

        await AssertFailsWith(ShareClassroomMaterialError.MessageTooLong, material.Id, new string('a', 2001));
    }

    [Theory]
    [InlineData(ClassroomAccessError.Forbidden, ShareClassroomMaterialError.Forbidden)]
    [InlineData(ClassroomAccessError.NotFound, ShareClassroomMaterialError.NotFound)]
    public async Task Handle_AccessRefused_MapsTheError(ClassroomAccessError accessError, ShareClassroomMaterialError error)
    {
        fixture.Refuse(accessError);

        await AssertFailsWith(error, Guid.NewGuid());
    }

    private CourseMaterial ArrangeMaterial(
        bool clean,
        Guid? courseId = null,
        Guid? uploadedBy = null,
        DateTimeOffset? uploadedAt = null)
    {
        var material = CourseMaterial.Create(
            Guid.NewGuid(),
            courseId ?? fixture.Course.Id,
            null,
            null,
            "notes.pdf",
            "application/pdf",
            2048,
            $"materials/{Guid.NewGuid():N}",
            uploadedBy ?? fixture.TeacherId,
            uploadedAt ?? Now.AddMinutes(-1));

        if (clean)
        {
            material.MarkClean(Now);
        }

        materials
            .Setup(r => r.GetByIdAsync(material.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(material);

        return material;
    }

    private Task<ShareClassroomMaterialResult> ShareAsync(Guid materialId, string? content) =>
        new ShareClassroomMaterialCommandHandler(
                fixture.Service.Object,
                materials.Object,
                userProfiles.Object,
                messages.Object,
                unitOfWork.Object,
                timeProvider.Object)
            .Handle(new ShareClassroomMaterialCommand(fixture.Classroom.Id, materialId, content), CancellationToken.None);

    private async Task AssertFailsWith(ShareClassroomMaterialError error, Guid materialId, string? content = null)
    {
        var result = await ShareAsync(materialId, content);

        Assert.False(result.Succeeded);
        Assert.Equal(error, result.Error);
        messages.Verify(r => r.AddAsync(It.IsAny<ClassroomMessage>(), It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}

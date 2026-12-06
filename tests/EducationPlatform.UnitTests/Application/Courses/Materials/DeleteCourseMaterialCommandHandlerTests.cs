using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Materials.Jobs;
using EducationPlatform.Application.Courses.Materials.UseCases.Commands.DeleteCourseMaterial;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.UnitTests.Application.Notifications;
using Moq;

namespace EducationPlatform.UnitTests.Application.Courses.Materials;

/// <summary>Spec 012 US3, research R10.</summary>
public sealed class DeleteCourseMaterialCommandHandlerTests
{
    private readonly Mock<ICourseMaterialRepository> materials = new();
    private readonly RecordingJobScheduler jobs = new();

    [Theory]
    [InlineData(ScanStatus.Clean)]
    [InlineData(ScanStatus.Pending)]
    [InlineData(ScanStatus.Infected)]
    public async Task Owner_RemovesAnyStatus_AndQueuesTheObjectDelete(ScanStatus status)
    {
        var kit = new ContentTestKit("Teacher");
        var material = Stored(kit, status);

        var result = await Handle(kit, material.Id);

        Assert.True(result.Succeeded);
        materials.Verify(x => x.Remove(material), Times.Once);
        Assert.Equal(new DeleteStoredFileJob(material.StorageKey), Assert.Single(jobs.Enqueued));
        kit.VerifySaved();
    }

    [Fact]
    public async Task Admin_CanRemove()
    {
        var kit = new ContentTestKit("Admin");
        var material = Stored(kit, ScanStatus.Clean);

        Assert.True((await Handle(kit, material.Id)).Succeeded);
    }

    [Fact]
    public async Task Student_GetsForbidden()
    {
        var kit = new ContentTestKit("Student").Enrolled();
        var material = Stored(kit, ScanStatus.Clean);

        var result = await Handle(kit, material.Id);

        Assert.Equal(DeleteCourseMaterialError.Forbidden, result.Error);
        VerifyNothingChanged(kit);
    }

    [Fact]
    public async Task OtherTeacher_GetsNotFound()
    {
        var kit = new ContentTestKit("Teacher", owner: false);
        var material = Stored(kit, ScanStatus.Clean);

        var result = await Handle(kit, material.Id);

        Assert.Equal(DeleteCourseMaterialError.NotFound, result.Error);
        VerifyNothingChanged(kit);
    }

    [Fact]
    public async Task ArchivedCourse_GetsCourseArchived()
    {
        var kit = new ContentTestKit("Teacher", archived: true);
        var material = Stored(kit, ScanStatus.Clean);

        var result = await Handle(kit, material.Id);

        Assert.Equal(DeleteCourseMaterialError.CourseArchived, result.Error);
        VerifyNothingChanged(kit);
    }

    [Fact]
    public async Task MissingMaterial_GetsNotFound()
    {
        var kit = new ContentTestKit("Teacher");

        var result = await Handle(kit, Guid.NewGuid());

        Assert.Equal(DeleteCourseMaterialError.NotFound, result.Error);
        VerifyNothingChanged(kit);
    }

    [Fact]
    public async Task DeletedByAnotherRequestFirst_GetsNotFound()
    {
        var kit = new ContentTestKit("Teacher");
        var material = Stored(kit, ScanStatus.Clean);
        kit.UnitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConcurrencyConflictException(new InvalidOperationException()));

        var result = await Handle(kit, material.Id);

        Assert.Equal(DeleteCourseMaterialError.NotFound, result.Error);
    }

    private CourseMaterial Stored(ContentTestKit kit, ScanStatus status)
    {
        var material = ContentTestKit.Material(kit.Course.Id, status);
        materials
            .Setup(x => x.GetByIdAsync(kit.Course.Id, material.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(material);
        return material;
    }

    private void VerifyNothingChanged(ContentTestKit kit)
    {
        materials.Verify(x => x.Remove(It.IsAny<CourseMaterial>()), Times.Never);
        Assert.Empty(jobs.Enqueued);
        kit.VerifyNotSaved();
    }

    private Task<DeleteCourseMaterialResult> Handle(ContentTestKit kit, Guid materialId) =>
        new DeleteCourseMaterialCommandHandler(kit.Access, materials.Object, jobs, kit.UnitOfWork.Object)
            .Handle(new DeleteCourseMaterialCommand(kit.Course.Id, materialId), CancellationToken.None);
}

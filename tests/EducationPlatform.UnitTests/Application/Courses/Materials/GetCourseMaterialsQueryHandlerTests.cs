using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Materials;
using EducationPlatform.Application.Courses.Materials.UseCases.Queries.GetCourseMaterials;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.Courses.Materials;

/// <summary>Spec 012 US2: who sees which materials, and the usage for staff only.</summary>
public sealed class GetCourseMaterialsQueryHandlerTests
{
    private readonly Mock<ICourseMaterialRepository> materials = new();
    private readonly MaterialOptions options = new() { QuotaBytes = 5000 };

    [Theory]
    [InlineData("Teacher")]
    [InlineData("Admin")]
    public async Task Staff_GetEveryStatusAndTheUsage(string role)
    {
        var kit = new ContentTestKit(role);
        IReadOnlyList<CourseMaterial> list = [ContentTestKit.Material(kit.Course.Id, ScanStatus.Pending)];
        materials.Setup(x => x.ListAsync(kit.Course.Id, false, It.IsAny<CancellationToken>())).ReturnsAsync(list);
        materials.Setup(x => x.GetUsageBytesAsync(kit.Course.Id, It.IsAny<CancellationToken>())).ReturnsAsync(1200);

        var result = await Handle(kit);

        Assert.True(result.Succeeded);
        Assert.Same(list, result.Materials);
        Assert.Equal(new MaterialUsage(1200, 5000), result.Usage);
    }

    [Fact]
    public async Task ActiveStudent_GetsCleanOnly_AndNoUsage()
    {
        var kit = new ContentTestKit("Student").Enrolled();
        IReadOnlyList<CourseMaterial> list = [ContentTestKit.Material(kit.Course.Id)];
        materials.Setup(x => x.ListAsync(kit.Course.Id, true, It.IsAny<CancellationToken>())).ReturnsAsync(list);

        var result = await Handle(kit);

        Assert.True(result.Succeeded);
        Assert.Same(list, result.Materials);
        Assert.Null(result.Usage);
        materials.Verify(x => x.ListAsync(kit.Course.Id, false, It.IsAny<CancellationToken>()), Times.Never);
        materials.Verify(x => x.GetUsageBytesAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ArchivedCourse_IsStillReadable()
    {
        var kit = new ContentTestKit("Student", archived: true).Enrolled();
        materials.Setup(x => x.ListAsync(kit.Course.Id, true, It.IsAny<CancellationToken>())).ReturnsAsync([]);

        Assert.True((await Handle(kit)).Succeeded);
    }

    [Theory]
    [InlineData(EnrollmentStatus.Withdrawn)]
    [InlineData(null)]
    public async Task StudentWithoutActiveEnrollment_GetsNotFound(EnrollmentStatus? status)
    {
        var kit = new ContentTestKit("Student");
        if (status is not null)
        {
            kit.Enrolled(status.Value);
        }

        var result = await Handle(kit);

        Assert.Equal(GetCourseMaterialsError.NotFound, result.Error);
        materials.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task OtherTeacher_GetsNotFound()
    {
        var result = await Handle(new ContentTestKit("Teacher", owner: false));

        Assert.Equal(GetCourseMaterialsError.NotFound, result.Error);
    }

    private Task<GetCourseMaterialsResult> Handle(ContentTestKit kit) =>
        new GetCourseMaterialsQueryHandler(kit.Access, materials.Object, options)
            .Handle(new GetCourseMaterialsQuery(kit.Course.Id), CancellationToken.None);
}

using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Materials.Jobs;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.UnitTests.Application.Notifications;
using Microsoft.Extensions.Logging;
using Moq;

namespace EducationPlatform.UnitTests.Application.Courses.Materials;

/// <summary>Spec 012 Edge Cases, research R6.</summary>
public sealed class RescanPendingMaterialsJobTests
{
    private readonly ContentTestKit kit = new("Teacher");
    private readonly Mock<ICourseMaterialRepository> materials = new();
    private readonly RecordingJobScheduler jobs = new();
    private readonly Mock<ILogger<RescanPendingMaterialsJob>> logger = new();

    [Fact]
    public async Task SchedulesAScanForEachPendingOlderThanTenMinutes_InOneSave()
    {
        var first = ContentTestKit.Material(kit.Course.Id, ScanStatus.Pending);
        var second = ContentTestKit.Material(kit.Course.Id, ScanStatus.Pending);
        materials
            .Setup(x => x.ListPendingOlderThanAsync(ContentTestKit.Now.AddMinutes(-10), 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync([first, second]);

        await Job().RunAsync(CancellationToken.None);

        Assert.Equal([new ScanCourseMaterialJob(first.Id), new ScanCourseMaterialJob(second.Id)], jobs.Enqueued);
        kit.VerifySaved();
        VerifyErrors(Times.Never());
    }

    [Fact]
    public async Task PendingForMoreThanADay_IsLoggedAsAnError()
    {
        var stuck = ContentTestKit.Material(kit.Course.Id, ScanStatus.Pending);
        kit.Time.Current = stuck.UploadedAt.AddHours(25);
        materials
            .Setup(x => x.ListPendingOlderThanAsync(It.IsAny<DateTimeOffset>(), 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync([stuck]);

        await Job().RunAsync(CancellationToken.None);

        Assert.Single(jobs.Enqueued);
        VerifyErrors(Times.Once());
    }

    private void VerifyErrors(Times times) =>
        logger.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception?>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            times);

    private RescanPendingMaterialsJob Job() =>
        new(materials.Object, jobs, kit.UnitOfWork.Object, kit.Time, logger.Object);
}

using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.Courses.Covers;
using EducationPlatform.Application.Courses.Covers.Jobs;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Models;
using EducationPlatform.UnitTests.Application.CourseInvitations;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EducationPlatform.UnitTests.Application.Courses.Covers;

public sealed class RescanPendingCourseCoversJobTests
{
    [Fact]
    public async Task Stale_uploads_are_rescheduled_and_handed_over_by_the_save()
    {
        var courses = new Mock<ICourseRepository>();
        var jobs = new Mock<IJobScheduler>();
        var unitOfWork = new Mock<IUnitOfWork>();
        var stale = new PendingCoverUpload(Guid.NewGuid(), Guid.NewGuid());
        courses
            .Setup(x => x.GetStalePendingCoverUploadsAsync(
                CoverTestKit.Now.AddMinutes(-10),
                RescanPendingCourseCoversJob.BatchSize,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([stale]);

        await new RescanPendingCourseCoversJob(
                courses.Object,
                jobs.Object,
                unitOfWork.Object,
                new CourseCoverOptions(),
                new TestClock(CoverTestKit.Now),
                NullLogger<RescanPendingCourseCoversJob>.Instance)
            .RunAsync(CancellationToken.None);

        jobs.Verify(x => x.Enqueue(new ProcessCourseCoverJob(stale.CourseId, stale.UploadId)), Times.Once);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}

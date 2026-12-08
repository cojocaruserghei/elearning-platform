using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.UnitTests.Domain.Entities;

public class CourseCoverTests
{
    private static readonly DateTimeOffset Created = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Later = Created.AddHours(1);
    private static readonly CoverCropArea Crop = CoverCropArea.Create(10, 20, 1280, 720);

    public static TheoryData<CourseStatus> Statuses => [CourseStatus.Draft, CourseStatus.Published, CourseStatus.Archived];

    private static Course NewCourse(CourseStatus status = CourseStatus.Draft)
    {
        var course = Course.Create("Algebra", null, Guid.NewGuid(), Created);
        if (status == CourseStatus.Published)
        {
            course.Publish(Created);
        }
        else if (status == CourseStatus.Archived)
        {
            course.Archive(Created);
        }

        return course;
    }

    [Theory]
    [MemberData(nameof(Statuses))]
    public void StartCoverUpload_sets_the_pending_upload_in_every_status(CourseStatus status)
    {
        var course = NewCourse(status);
        var uploadId = Guid.NewGuid();

        var replaced = course.StartCoverUpload(uploadId, Crop, Later);

        Assert.Null(replaced);
        Assert.Equal(uploadId, course.PendingCoverUploadId);
        Assert.Equal(Crop, course.PendingCoverCrop);
        Assert.Equal(CourseCoverUploadStatus.Scanning, course.CoverUploadStatus);
        Assert.Null(course.CoverId);
        Assert.Equal(Later, course.UpdatedAt);
    }

    [Fact]
    public void StartCoverUpload_returns_the_upload_it_replaced()
    {
        var course = NewCourse();
        var first = Guid.NewGuid();
        course.StartCoverUpload(first, Crop, Created);

        var replaced = course.StartCoverUpload(Guid.NewGuid(), Crop, Later);

        Assert.Equal(first, replaced);
    }

    [Fact]
    public void StartCoverUpload_refuses_an_empty_id()
    {
        Assert.Throws<ArgumentException>(() => NewCourse().StartCoverUpload(Guid.Empty, Crop, Later));
    }

    [Theory]
    [MemberData(nameof(Statuses))]
    public void CompleteCoverUpload_makes_the_pending_upload_the_cover(CourseStatus status)
    {
        var course = NewCourse(status);
        var first = Guid.NewGuid();
        course.StartCoverUpload(first, Crop, Created);
        course.CompleteCoverUpload(first, Created, out _);
        var second = Guid.NewGuid();
        course.StartCoverUpload(second, Crop, Created);

        var completed = course.CompleteCoverUpload(second, Later, out var previous);

        Assert.True(completed);
        Assert.Equal(first, previous);
        Assert.Equal(second, course.CoverId);
        Assert.Null(course.PendingCoverUploadId);
        Assert.Null(course.PendingCoverCrop);
        Assert.Null(course.CoverUploadStatus);
        Assert.Equal(Later, course.UpdatedAt);
    }

    [Fact]
    public void CompleteCoverUpload_ignores_a_stale_upload()
    {
        var course = NewCourse();
        var pending = Guid.NewGuid();
        course.StartCoverUpload(pending, Crop, Created);

        var completed = course.CompleteCoverUpload(Guid.NewGuid(), Later, out var previous);

        Assert.False(completed);
        Assert.Null(previous);
        Assert.Null(course.CoverId);
        Assert.Equal(pending, course.PendingCoverUploadId);
        Assert.Equal(Created, course.UpdatedAt);
    }

    [Theory]
    [MemberData(nameof(Statuses))]
    public void RejectCoverUpload_keeps_the_cover_and_sets_rejected(CourseStatus status)
    {
        var course = NewCourse(status);
        var cover = Guid.NewGuid();
        course.StartCoverUpload(cover, Crop, Created);
        course.CompleteCoverUpload(cover, Created, out _);
        var upload = Guid.NewGuid();
        course.StartCoverUpload(upload, Crop, Created);

        var rejected = course.RejectCoverUpload(upload, Later);

        Assert.True(rejected);
        Assert.Equal(cover, course.CoverId);
        Assert.Null(course.PendingCoverUploadId);
        Assert.Null(course.PendingCoverCrop);
        Assert.Equal(CourseCoverUploadStatus.Rejected, course.CoverUploadStatus);
        Assert.Equal(Later, course.UpdatedAt);
    }

    [Fact]
    public void RejectCoverUpload_ignores_a_stale_upload()
    {
        var course = NewCourse();
        course.StartCoverUpload(Guid.NewGuid(), Crop, Created);

        Assert.False(course.RejectCoverUpload(Guid.NewGuid(), Later));
        Assert.Equal(CourseCoverUploadStatus.Scanning, course.CoverUploadStatus);
    }

    [Fact]
    public void Rejected_stays_until_the_next_upload()
    {
        var course = NewCourse();
        var upload = Guid.NewGuid();
        course.StartCoverUpload(upload, Crop, Created);
        course.RejectCoverUpload(upload, Created);

        Assert.Equal(CourseCoverUploadStatus.Rejected, course.CoverUploadStatus);

        course.StartCoverUpload(Guid.NewGuid(), Crop, Later);

        Assert.Equal(CourseCoverUploadStatus.Scanning, course.CoverUploadStatus);
    }

    [Theory]
    [MemberData(nameof(Statuses))]
    public void RemoveCover_clears_everything_and_returns_what_was_removed(CourseStatus status)
    {
        var course = NewCourse(status);
        var cover = Guid.NewGuid();
        course.StartCoverUpload(cover, Crop, Created);
        course.CompleteCoverUpload(cover, Created, out _);
        var pending = Guid.NewGuid();
        course.StartCoverUpload(pending, Crop, Created);

        var removed = course.RemoveCover(Later);

        Assert.Equal((cover, pending), (removed.CoverId, removed.PendingUploadId));
        Assert.Null(course.CoverId);
        Assert.Null(course.PendingCoverUploadId);
        Assert.Null(course.PendingCoverCrop);
        Assert.Null(course.CoverUploadStatus);
        Assert.Equal(Later, course.UpdatedAt);
    }

    [Fact]
    public void RemoveCover_clears_rejected()
    {
        var course = NewCourse();
        var upload = Guid.NewGuid();
        course.StartCoverUpload(upload, Crop, Created);
        course.RejectCoverUpload(upload, Created);

        course.RemoveCover(Later);

        Assert.Null(course.CoverUploadStatus);
    }
}

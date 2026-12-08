using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.Common.Storage;
using EducationPlatform.Application.Courses.Covers.Jobs;
using EducationPlatform.Application.Courses.Covers.UseCases.Commands.UploadCourseCover;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Materials.Jobs;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.UnitTests.Application.CourseInvitations;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EducationPlatform.UnitTests.Application.Courses.Covers;

public sealed class UploadCourseCoverCommandHandlerTests
{
    private readonly Guid teacherId = Guid.NewGuid();
    private readonly Mock<ICourseRepository> courses = new();
    private readonly Mock<IFileStorage> storage = new();
    private readonly Mock<IJobScheduler> jobs = new();
    private readonly Mock<IUnitOfWork> unitOfWork = new();
    private readonly List<string> stored = [];

    public UploadCourseCoverCommandHandlerTests()
    {
        storage
            .Setup(x => x.PutAsync(It.IsAny<string>(), It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<string, Stream, string, CancellationToken>((key, _, _, _) => stored.Add(key))
            .Returns(Task.CompletedTask);
    }

    private UploadCourseCoverCommandHandler Handler(Mock<ICurrentUser> user) =>
        new(
            user.Object,
            courses.Object,
            storage.Object,
            jobs.Object,
            unitOfWork.Object,
            new TestClock(CoverTestKit.Now),
            NullLogger<UploadCourseCoverCommandHandler>.Instance);

    private static UploadCourseCoverCommand Command(Guid courseId, Stream? content = null, int cropWidth = 1280)
    {
        var stream = content ?? CoverTestKit.JpegBytes();
        return new UploadCourseCoverCommand(courseId, stream, stream.Length, 0, 0, cropWidth, 720);
    }

    private Course Setup(Course course)
    {
        courses.Setup(x => x.GetByIdAsync(course.Id, It.IsAny<CancellationToken>())).ReturnsAsync(course);
        return course;
    }

    [Fact]
    public async Task The_owner_stores_the_original_marks_scanning_and_enqueues_the_job()
    {
        var course = Setup(CoverTestKit.NewCourse(teacherId));

        var result = await Handler(CoverTestKit.User(teacherId, "Teacher")).Handle(Command(course.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(CourseCoverUploadStatus.Scanning, result.CoverUploadStatus);
        var uploadId = course.PendingCoverUploadId!.Value;
        Assert.Equal([StorageKeys.CourseCoverOriginal(course.Id, uploadId)], stored);
        Assert.Equal(CourseCoverUploadStatus.Scanning, course.CoverUploadStatus);
        jobs.Verify(x => x.Enqueue(new ProcessCourseCoverJob(course.Id, uploadId)), Times.Once);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(CourseStatus.Draft)]
    [InlineData(CourseStatus.Published)]
    [InlineData(CourseStatus.Archived)]
    public async Task An_admin_can_set_another_teachers_cover_in_every_status(CourseStatus status)
    {
        var course = Setup(CoverTestKit.NewCourse(teacherId, status));

        var result = await Handler(CoverTestKit.User(Guid.NewGuid(), "Admin")).Handle(Command(course.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.NotNull(course.PendingCoverUploadId);
    }

    [Theory]
    [InlineData("Teacher")]
    [InlineData("Student")]
    public async Task Another_teacher_or_a_student_is_forbidden(string role)
    {
        var course = Setup(CoverTestKit.NewCourse(teacherId, CourseStatus.Published));

        var result = await Handler(CoverTestKit.User(Guid.NewGuid(), role)).Handle(Command(course.Id), CancellationToken.None);

        Assert.Equal(UploadCourseCoverError.Forbidden, result.Error);
        Assert.Empty(stored);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task An_unknown_course_is_not_found()
    {
        var result = await Handler(CoverTestKit.User(teacherId, "Teacher")).Handle(Command(Guid.NewGuid()), CancellationToken.None);

        Assert.Equal(UploadCourseCoverError.NotFound, result.Error);
    }

    [Fact]
    public async Task A_file_that_is_not_an_image_by_content_is_unsupported()
    {
        var course = Setup(CoverTestKit.NewCourse(teacherId));
        var pdf = new MemoryStream("%PDF-1.7 hello"u8.ToArray());

        var result = await Handler(CoverTestKit.User(teacherId, "Teacher")).Handle(Command(course.Id, pdf), CancellationToken.None);

        Assert.Equal(UploadCourseCoverError.UnsupportedType, result.Error);
        Assert.Empty(stored);
    }

    [Fact]
    public async Task An_empty_file_is_refused()
    {
        var course = Setup(CoverTestKit.NewCourse(teacherId));

        var result = await Handler(CoverTestKit.User(teacherId, "Teacher"))
            .Handle(Command(course.Id, new MemoryStream()), CancellationToken.None);

        Assert.Equal(UploadCourseCoverError.EmptyFile, result.Error);
    }

    [Fact]
    public async Task An_invalid_crop_is_refused()
    {
        var course = Setup(CoverTestKit.NewCourse(teacherId));

        var result = await Handler(CoverTestKit.User(teacherId, "Teacher"))
            .Handle(Command(course.Id, cropWidth: 1000), CancellationToken.None);

        Assert.Equal(UploadCourseCoverError.InvalidCrop, result.Error);
        Assert.Empty(stored);
    }

    [Fact]
    public async Task A_replaced_pending_upload_has_its_original_deleted()
    {
        var course = Setup(CoverTestKit.NewCourse(teacherId));
        var older = Guid.NewGuid();
        course.StartCoverUpload(older, CoverTestKit.Crop, CoverTestKit.Now);

        await Handler(CoverTestKit.User(teacherId, "Teacher")).Handle(Command(course.Id), CancellationToken.None);

        jobs.Verify(
            x => x.Enqueue(new DeleteStoredFileJob(StorageKeys.CourseCoverOriginal(course.Id, older))),
            Times.Once);
    }

    [Fact]
    public async Task A_conflict_on_the_first_save_rereads_the_course_and_retries_once()
    {
        var first = CoverTestKit.NewCourse(teacherId);
        var reread = CoverTestKit.NewCourse(teacherId);
        typeof(Course).GetProperty(nameof(Course.Id))!.SetValue(reread, first.Id);
        courses
            .SetupSequence(x => x.GetByIdAsync(first.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(first)
            .ReturnsAsync(reread);
        unitOfWork
            .SetupSequence(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConcurrencyConflictException(new InvalidOperationException()))
            .ReturnsAsync(1);

        var result = await Handler(CoverTestKit.User(teacherId, "Teacher")).Handle(Command(first.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(CourseCoverUploadStatus.Scanning, reread.CoverUploadStatus);
        unitOfWork.Verify(x => x.DiscardChanges(), Times.Once);
        Assert.Single(stored);
        storage.Verify(x => x.DeleteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task A_second_conflict_throws_and_deletes_the_stored_original()
    {
        var course = Setup(CoverTestKit.NewCourse(teacherId));
        unitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConcurrencyConflictException(new InvalidOperationException()));

        await Assert.ThrowsAsync<ConcurrencyConflictException>(() =>
            Handler(CoverTestKit.User(teacherId, "Teacher")).Handle(Command(course.Id), CancellationToken.None));

        storage.Verify(x => x.DeleteAsync(stored.Single(), It.IsAny<CancellationToken>()), Times.Once);
    }
}

using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.Common.Storage;
using EducationPlatform.Application.Courses.Covers.UseCases.Commands.RemoveCourseCover;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Materials.Jobs;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.UnitTests.Application.CourseInvitations;
using Moq;

namespace EducationPlatform.UnitTests.Application.Courses.Covers;

public sealed class RemoveCourseCoverCommandHandlerTests
{
    private readonly Guid teacherId = Guid.NewGuid();
    private readonly Mock<ICourseRepository> courses = new();
    private readonly Mock<IJobScheduler> jobs = new();
    private readonly Mock<IUnitOfWork> unitOfWork = new();

    private RemoveCourseCoverCommandHandler Handler(Mock<ICurrentUser> user) =>
        new(user.Object, courses.Object, jobs.Object, unitOfWork.Object, new TestClock(CoverTestKit.Now));

    private Course Setup(Course course)
    {
        courses.Setup(x => x.GetByIdAsync(course.Id, It.IsAny<CancellationToken>())).ReturnsAsync(course);
        return course;
    }

    [Fact]
    public async Task The_owner_removes_the_cover_and_its_folder_is_deleted()
    {
        var coverId = Guid.NewGuid();
        var course = Setup(CoverTestKit.WithCover(CoverTestKit.NewCourse(teacherId), coverId));

        var result = await Handler(CoverTestKit.User(teacherId, "Teacher"))
            .Handle(new RemoveCourseCoverCommand(course.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Null(course.CoverId);
        jobs.Verify(
            x => x.Enqueue(new DeleteStoredFolderJob(StorageKeys.CourseCoverPrefix(course.Id, coverId))),
            Times.Once);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task A_pending_upload_is_dropped_too()
    {
        var pending = Guid.NewGuid();
        var course = Setup(CoverTestKit.NewCourse(teacherId));
        course.StartCoverUpload(pending, CoverTestKit.Crop, CoverTestKit.Now);

        await Handler(CoverTestKit.User(teacherId, "Teacher"))
            .Handle(new RemoveCourseCoverCommand(course.Id), CancellationToken.None);

        Assert.Null(course.PendingCoverUploadId);
        Assert.Null(course.CoverUploadStatus);
        jobs.Verify(
            x => x.Enqueue(new DeleteStoredFolderJob(StorageKeys.CourseCoverPrefix(course.Id, pending))),
            Times.Once);
    }

    [Fact]
    public async Task No_cover_succeeds_without_a_job_or_a_save()
    {
        var course = Setup(CoverTestKit.NewCourse(teacherId));

        var result = await Handler(CoverTestKit.User(teacherId, "Teacher"))
            .Handle(new RemoveCourseCoverCommand(course.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
        jobs.Verify(x => x.Enqueue(It.IsAny<DeleteStoredFolderJob>()), Times.Never);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(CourseStatus.Draft)]
    [InlineData(CourseStatus.Published)]
    [InlineData(CourseStatus.Archived)]
    public async Task An_admin_can_remove_another_teachers_cover_in_every_status(CourseStatus status)
    {
        var course = Setup(CoverTestKit.WithCover(CoverTestKit.NewCourse(teacherId, status), Guid.NewGuid()));

        var result = await Handler(CoverTestKit.User(Guid.NewGuid(), "Admin"))
            .Handle(new RemoveCourseCoverCommand(course.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Null(course.CoverId);
    }

    [Theory]
    [InlineData("Teacher")]
    [InlineData("Student")]
    public async Task Another_teacher_or_a_student_is_forbidden(string role)
    {
        var course = Setup(CoverTestKit.WithCover(CoverTestKit.NewCourse(teacherId), Guid.NewGuid()));

        var result = await Handler(CoverTestKit.User(Guid.NewGuid(), role))
            .Handle(new RemoveCourseCoverCommand(course.Id), CancellationToken.None);

        Assert.Equal(RemoveCourseCoverError.Forbidden, result.Error);
        Assert.NotNull(course.CoverId);
    }

    [Fact]
    public async Task An_unknown_course_is_not_found()
    {
        var result = await Handler(CoverTestKit.User(teacherId, "Teacher"))
            .Handle(new RemoveCourseCoverCommand(Guid.NewGuid()), CancellationToken.None);

        Assert.Equal(RemoveCourseCoverError.NotFound, result.Error);
    }

    [Fact]
    public async Task A_conflict_on_the_first_save_retries_once()
    {
        var course = Setup(CoverTestKit.WithCover(CoverTestKit.NewCourse(teacherId), Guid.NewGuid()));
        var reread = CoverTestKit.WithCover(CoverTestKit.NewCourse(teacherId), Guid.NewGuid());
        typeof(Course).GetProperty(nameof(Course.Id))!.SetValue(reread, course.Id);
        courses
            .SetupSequence(x => x.GetByIdAsync(course.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course)
            .ReturnsAsync(reread);
        unitOfWork
            .SetupSequence(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConcurrencyConflictException(new InvalidOperationException()))
            .ReturnsAsync(1);

        var result = await Handler(CoverTestKit.User(teacherId, "Teacher"))
            .Handle(new RemoveCourseCoverCommand(course.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Null(reread.CoverId);
        unitOfWork.Verify(x => x.DiscardChanges(), Times.Once);
    }
}

using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.CourseInvitations.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.UseCases.Commands.DeleteCourse;
using EducationPlatform.Application.Courses.UseCases.Commands.PublishCourse;
using EducationPlatform.Application.Courses.UseCases.Commands.ReassignCourseTeacher;
using EducationPlatform.Application.Courses.UseCases.Commands.RestoreCourse;
using EducationPlatform.Application.Courses.UseCases.Commands.UnpublishCourse;
using EducationPlatform.Application.Courses.UseCases.Commands.UpdateCourseDetails;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.UnitTests.Application.CourseInvitations;
using Moq;

namespace EducationPlatform.UnitTests.Application.Courses;

/// <summary>
/// 019 research R7: <c>Course</c> has a row version, so each course command re-reads the course and tries
/// once more when its save meets a concurrent write (for example a finishing cover job).
/// </summary>
public sealed class CourseCommandConcurrencyRetryTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 10, 0, 0, TimeSpan.Zero);

    private readonly Guid courseId = Guid.NewGuid();
    private readonly Guid teacherId = Guid.NewGuid();
    private readonly Mock<IUnitOfWork> unitOfWork = new();
    private readonly Mock<ICourseRepository> courses = new();
    private readonly Mock<ICurrentUser> currentUser = new();
    private readonly TestClock time = new(Now);
    private int reads;

    public static TheoryData<string> Commands =>
        ["UpdateCourseDetails", "PublishCourse", "UnpublishCourse", "ReassignCourseTeacher", "RestoreCourse", "DeleteCourse"];

    [Theory]
    [MemberData(nameof(Commands))]
    public async Task A_conflict_on_the_first_save_rereads_the_course_and_retries_once(string command)
    {
        SetUp(command);
        var saves = 0;
        unitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(() => ++saves == 1
                ? Task.FromException<int>(new ConcurrencyConflictException(new InvalidOperationException()))
                : Task.FromResult(1));

        var succeeded = await RunAsync(command);

        Assert.True(succeeded);
        Assert.Equal(2, reads);
        Assert.Equal(2, saves);
        unitOfWork.Verify(x => x.DiscardChanges(), Times.Once);
    }

    [Theory]
    [MemberData(nameof(Commands))]
    public async Task A_second_conflict_is_not_caught(string command)
    {
        SetUp(command);
        unitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConcurrencyConflictException(new InvalidOperationException()));

        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => RunAsync(command));
        Assert.Equal(2, reads);
    }

    private void SetUp(string command)
    {
        var status = command switch
        {
            "UnpublishCourse" => CourseStatus.Published,
            "RestoreCourse" => CourseStatus.Archived,
            _ => CourseStatus.Draft
        };

        // A fresh course on every read, as the database gives after DiscardChanges.
        courses
            .Setup(x => x.GetByIdAsync(courseId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                reads++;
                var course = Course.Create("Algebra", null, teacherId, Now.AddDays(-1));
                if (status == CourseStatus.Published)
                {
                    course.Publish(Now.AddDays(-1));
                }
                else if (status == CourseStatus.Archived)
                {
                    course.Archive(Now.AddDays(-1));
                }

                typeof(Course).GetProperty(nameof(Course.Id))!.SetValue(course, courseId);
                return course;
            });
        courses
            .Setup(x => x.HasContentAsync(courseId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var adminOnly = command is "ReassignCourseTeacher" or "RestoreCourse";
        currentUser.SetupGet(x => x.IsAuthenticated).Returns(true);
        currentUser.SetupGet(x => x.UserId).Returns(adminOnly ? Guid.NewGuid() : teacherId);
        currentUser.Setup(x => x.IsInRole(It.IsAny<string>()))
            .Returns<string>(role => role == (adminOnly ? "Admin" : "Teacher"));
    }

    private async Task<bool> RunAsync(string command)
    {
        switch (command)
        {
            case "UpdateCourseDetails":
                return (await new UpdateCourseDetailsCommandHandler(unitOfWork.Object, courses.Object, currentUser.Object, time)
                    .Handle(new UpdateCourseDetailsCommand(courseId, "Geometry", null), CancellationToken.None)).Succeeded;
            case "PublishCourse":
                return (await new PublishCourseCommandHandler(unitOfWork.Object, courses.Object, currentUser.Object, time)
                    .Handle(new PublishCourseCommand(courseId), CancellationToken.None)).Succeeded;
            case "UnpublishCourse":
                var invitations = new Mock<ICourseInvitationRepository>();
                invitations
                    .Setup(x => x.GetPendingByCourseForUpdateAsync(courseId, It.IsAny<CancellationToken>()))
                    .ReturnsAsync([]);
                return (await new UnpublishCourseCommandHandler(
                        unitOfWork.Object, courses.Object, currentUser.Object, time, invitations.Object)
                    .Handle(new UnpublishCourseCommand(courseId), CancellationToken.None)).Succeeded;
            case "ReassignCourseTeacher":
                var teachers = new Mock<ITeacherValidator>();
                teachers.Setup(x => x.IsActiveTeacherAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                    .ReturnsAsync(true);
                var sessions = new Mock<ICourseSessionRepository>();
                sessions.Setup(x => x.GetByCourseAsync(courseId, It.IsAny<CancellationToken>()))
                    .ReturnsAsync([]);
                return (await new ReassignCourseTeacherCommandHandler(
                        unitOfWork.Object,
                        courses.Object,
                        sessions.Object,
                        new Mock<ICourseTeacherChangeRepository>().Object,
                        teachers.Object,
                        new Mock<IUserProfileRepository>().Object,
                        new Mock<ICourseTeacherNotifier>().Object,
                        currentUser.Object,
                        time)
                    .Handle(new ReassignCourseTeacherCommand(courseId, Guid.NewGuid()), CancellationToken.None)).Succeeded;
            case "RestoreCourse":
                return (await new RestoreCourseCommandHandler(unitOfWork.Object, courses.Object, currentUser.Object, time)
                    .Handle(new RestoreCourseCommand(courseId), CancellationToken.None)).Succeeded;
            default:
                return (await new DeleteCourseCommandHandler(
                        unitOfWork.Object, courses.Object, currentUser.Object, new Mock<IJobScheduler>().Object)
                    .Handle(new DeleteCourseCommand(courseId), CancellationToken.None)).Succeeded;
        }
    }
}

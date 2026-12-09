
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.CourseInvitations.Interfaces;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.Identity.DTO;
using EducationPlatform.Application.Identity.Interfaces;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Application.Enrollments.Exceptions;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.Enrollments.UseCases.Commands.EnrollStudent;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.Enrollments;

public sealed class EnrollStudentCommandHandlerTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Handle_StudentEnrollingInPublishedCourse_ReturnsSuccess()
    {
        var studentId = Guid.NewGuid();
        var course = CreatePublishedCourse();

        var (handler, enrollmentRepository, unitOfWork) =
            CreateHandler(course, studentId, ["Student"]);

        var result = await handler.Handle(
            new EnrollStudentCommand(course.Id),
            CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Null(result.Error);
        Assert.NotNull(result.Enrollment);
        Assert.Equal(course.Id, result.Enrollment.CourseId);
        Assert.Equal(studentId, result.Enrollment.StudentId);
        Assert.Equal(EnrollmentStatus.Active, result.Enrollment.Status);
        Assert.Equal(Now, result.Enrollment.EnrolledAt);
        Assert.Null(result.Enrollment.WithdrawnAt);

        enrollmentRepository.Verify(
            x => x.AddAsync(
                It.IsAny<Enrollment>(),
                It.IsAny<CancellationToken>()),
            Times.Once);

        unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_TeacherEnrolling_ReturnsForbidden()
    {
        var course = CreatePublishedCourse();

        var (handler, enrollmentRepository, unitOfWork) =
            CreateHandler(course, Guid.NewGuid(), ["Teacher"]);

        var result = await handler.Handle(
            new EnrollStudentCommand(course.Id),
            CancellationToken.None);

        Assert.Equal(EnrollStudentError.Forbidden, result.Error);

        VerifyNotSaved(enrollmentRepository, unitOfWork);
    }

    [Fact]
    public async Task Handle_AdminEnrolling_ReturnsForbidden()
    {
        var course = CreatePublishedCourse();

        var (handler, enrollmentRepository, unitOfWork) =
            CreateHandler(course, Guid.NewGuid(), ["Admin"]);

        var result = await handler.Handle(
            new EnrollStudentCommand(course.Id),
            CancellationToken.None);

        Assert.Equal(EnrollStudentError.Forbidden, result.Error);

        VerifyNotSaved(enrollmentRepository, unitOfWork);
    }

    [Fact]
    public async Task Handle_UnauthenticatedUser_ReturnsForbidden()
    {
        var course = CreatePublishedCourse();

        var (handler, enrollmentRepository, unitOfWork) =
            CreateHandler(
                course,
                null,
                ["Student"],
                isAuthenticated: false);

        var result = await handler.Handle(
            new EnrollStudentCommand(course.Id),
            CancellationToken.None);

        Assert.Equal(EnrollStudentError.Forbidden, result.Error);

        VerifyNotSaved(enrollmentRepository, unitOfWork);
    }

    [Fact]
    public async Task Handle_AuthenticatedUserWithoutId_ReturnsForbidden()
    {
        var course = CreatePublishedCourse();

        var (handler, enrollmentRepository, unitOfWork) =
            CreateHandler(course, null, ["Student"]);

        var result = await handler.Handle(
            new EnrollStudentCommand(course.Id),
            CancellationToken.None);

        Assert.Equal(EnrollStudentError.Forbidden, result.Error);

        VerifyNotSaved(enrollmentRepository, unitOfWork);
    }

    [Fact]
    public async Task Handle_CourseDoesNotExist_ReturnsCourseNotFound()
    {
        var (handler, enrollmentRepository, unitOfWork) =
            CreateHandler(null, Guid.NewGuid(), ["Student"]);

        var result = await handler.Handle(
            new EnrollStudentCommand(Guid.NewGuid()),
            CancellationToken.None);

        Assert.Equal(EnrollStudentError.CourseNotFound, result.Error);

        VerifyNotSaved(enrollmentRepository, unitOfWork);
    }

    [Theory]
    [InlineData(CourseStatus.Draft)]
    [InlineData(CourseStatus.Archived)]
    public async Task Handle_CourseIsNotPublished_ReturnsCourseNotAvailable(
        CourseStatus status)
    {
        var course = CreateCourse(status);

        var (handler, enrollmentRepository, unitOfWork) =
            CreateHandler(course, Guid.NewGuid(), ["Student"]);

        var result = await handler.Handle(
            new EnrollStudentCommand(course.Id),
            CancellationToken.None);

        Assert.Equal(
            EnrollStudentError.CourseNotAvailable,
            result.Error);

        VerifyNotSaved(enrollmentRepository, unitOfWork);
    }

    [Fact]
    public async Task Handle_StudentAlreadyEnrolled_ReturnsAlreadyEnrolled()
    {
        var studentId = Guid.NewGuid();
        var course = CreatePublishedCourse();

        var existingEnrollment = Enrollment.Create(
            course.Id,
            studentId,
            Now.AddDays(-5));

        var (handler, enrollmentRepository, unitOfWork) =
            CreateHandler(
                course,
                studentId,
                ["Student"],
                existingEnrollment);

        var result = await handler.Handle(
            new EnrollStudentCommand(course.Id),
            CancellationToken.None);

        Assert.Equal(
            EnrollStudentError.AlreadyEnrolled,
            result.Error);

        Assert.Equal(EnrollmentStatus.Active, existingEnrollment.Status);

        enrollmentRepository.Verify(
            x => x.AddAsync(
                It.IsAny<Enrollment>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        VerifyNotSaved(unitOfWork);
    }

    [Fact]
    public async Task Handle_ConcurrentEnrollmentAttempt_ReturnsAlreadyEnrolled()
    {
        var studentId = Guid.NewGuid();
        var course = CreatePublishedCourse();

        var (handler, enrollmentRepository, unitOfWork) =
            CreateHandler(course, studentId, ["Student"]);

        unitOfWork
            .Setup(x => x.SaveChangesAsync(
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(
                new DuplicateEnrollmentException(
                    new Exception("Unique constraint violation.")));

        var result = await handler.Handle(
            new EnrollStudentCommand(course.Id),
            CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(
            EnrollStudentError.AlreadyEnrolled,
            result.Error);
        Assert.Null(result.Enrollment);

        enrollmentRepository.Verify(
            x => x.AddAsync(
                It.IsAny<Enrollment>(),
                It.IsAny<CancellationToken>()),
            Times.Once);

        unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_StudentReEnrollingAfterWithdrawal_ReactivatesEnrollment()
    {
        var studentId = Guid.NewGuid();
        var course = CreatePublishedCourse();

        var originalEnrollmentDate = Now.AddDays(-10);
        var withdrawalDate = Now.AddDays(-5);

        var existingEnrollment = Enrollment.Create(
            course.Id,
            studentId,
            originalEnrollmentDate);

        existingEnrollment.Withdraw(withdrawalDate);

        var originalEnrollmentId = existingEnrollment.Id;

        var (handler, enrollmentRepository, unitOfWork) =
            CreateHandler(
                course,
                studentId,
                ["Student"],
                existingEnrollment);

        var result = await handler.Handle(
            new EnrollStudentCommand(course.Id),
            CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.NotNull(result.Enrollment);
        Assert.Same(existingEnrollment, result.Enrollment);

        Assert.Equal(originalEnrollmentId, result.Enrollment?.Id);
        Assert.Equal(EnrollmentStatus.Active, result.Enrollment?.Status);
        Assert.Equal(Now, result.Enrollment?.EnrolledAt);
        Assert.Null(result.Enrollment?.WithdrawnAt);

        enrollmentRepository.Verify(
            x => x.AddAsync(
                It.IsAny<Enrollment>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_NewEnrollment_UsesCurrentUserId()
    {
        var studentId = Guid.NewGuid();
        var course = CreatePublishedCourse();

        var (handler, enrollmentRepository, _) =
            CreateHandler(course, studentId, ["Student"]);

        await handler.Handle(
            new EnrollStudentCommand(course.Id),
            CancellationToken.None);

        enrollmentRepository.Verify(
            x => x.AddAsync(
                It.Is<Enrollment>(enrollment =>
                    enrollment.StudentId == studentId &&
                    enrollment.CourseId == course.Id),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_StudentRemovedByStaff_ReturnsRemovedByStaffAndKeepsBlock()
    {
        var studentId = Guid.NewGuid();
        var course = CreatePublishedCourse();

        var existingEnrollment = Enrollment.Create(course.Id, studentId, Now.AddDays(-10));
        existingEnrollment.RemoveByStaff(Guid.NewGuid(), Now.AddDays(-5));

        var (handler, enrollmentRepository, unitOfWork) =
            CreateHandler(
                course,
                studentId,
                ["Student"],
                existingEnrollment);

        var result = await handler.Handle(
            new EnrollStudentCommand(course.Id),
            CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(EnrollStudentError.RemovedByStaff, result.Error);
        Assert.Equal(EnrollmentStatus.Withdrawn, existingEnrollment.Status);
        Assert.True(existingEnrollment.IsBlocked);

        VerifyNotSaved(enrollmentRepository, unitOfWork);
    }

    [Fact]
    public async Task Handle_NewEnrollment_NotifiesTheTeacherOnce_WithTheDisplayName_BeforeSaving()
    {
        var studentId = Guid.NewGuid();
        var course = CreatePublishedCourse();
        var steps = new List<string>();
        var notifier = RecordingNotifier(steps);
        var unitOfWork = RecordingUnitOfWork(steps);

        var (handler, _, _) = CreateHandler(
            course, studentId, ["Student"], notifier: notifier, unitOfWork: unitOfWork);

        var result = await handler.Handle(new EnrollStudentCommand(course.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
        notifier.Verify(
            x => x.StudentEnrolledAsync(course, "Ana", false, It.IsAny<CancellationToken>()),
            Times.Once);
        Assert.Equal(["notify", "save"], steps);
    }

    [Fact]
    public async Task Handle_ReEnrollment_NotifiesTheTeacherOnce_BeforeSaving()
    {
        var studentId = Guid.NewGuid();
        var course = CreatePublishedCourse();
        var withdrawn = Enrollment.Create(course.Id, studentId, Now.AddDays(-3));
        withdrawn.Withdraw(Now.AddDays(-1));
        var steps = new List<string>();
        var notifier = RecordingNotifier(steps);

        var (handler, _, _) = CreateHandler(
            course, studentId, ["Student"], withdrawn, notifier: notifier, unitOfWork: RecordingUnitOfWork(steps));

        var result = await handler.Handle(new EnrollStudentCommand(course.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
        notifier.Verify(
            x => x.StudentEnrolledAsync(course, "Ana", false, It.IsAny<CancellationToken>()),
            Times.Once);
        Assert.Equal(["notify", "save"], steps);
    }

    [Fact]
    public async Task Handle_NeverPassesTheEmailAddress()
    {
        var notifier = new Mock<IEnrollmentNotifier>();
        var course = CreatePublishedCourse();

        var (handler, _, _) = CreateHandler(course, Guid.NewGuid(), ["Student"], notifier: notifier);

        await handler.Handle(new EnrollStudentCommand(course.Id), CancellationToken.None);

        notifier.Verify(
            x => x.StudentEnrolledAsync(
                It.IsAny<Course>(),
                It.Is<string?>(name => name != null && name.Contains('@')),
                It.IsAny<bool>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_Failures_NotifyNobody()
    {
        var studentId = Guid.NewGuid();
        var published = CreatePublishedCourse();
        var active = Enrollment.Create(published.Id, studentId, Now.AddDays(-1));
        var blocked = Enrollment.Create(published.Id, studentId, Now.AddDays(-5));
        blocked.RemoveByStaff(Guid.NewGuid(), Now.AddDays(-2));
        var notifier = new Mock<IEnrollmentNotifier>();

        var attempts = new[]
        {
            CreateHandler(published, studentId, ["Teacher"], notifier: notifier).Handler,
            CreateHandler(null, studentId, ["Student"], notifier: notifier).Handler,
            CreateHandler(CreateCourse(CourseStatus.Draft), studentId, ["Student"], notifier: notifier).Handler,
            CreateHandler(published, studentId, ["Student"], active, notifier: notifier).Handler,
            CreateHandler(published, studentId, ["Student"], blocked, notifier: notifier).Handler,
        };

        foreach (var handler in attempts)
        {
            Assert.False((await handler.Handle(new EnrollStudentCommand(published.Id), CancellationToken.None)).Succeeded);
        }

        notifier.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_ConcurrentEnrollment_NotifiesOnlyInsideTheFailedSave()
    {
        // The notification is added to the same unit of work, so the failed save drops it with the enrollment.
        var course = CreatePublishedCourse();
        var steps = new List<string>();
        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Callback(() => steps.Add("save"))
            .ThrowsAsync(new DuplicateEnrollmentException(new Exception("Unique constraint violation.")));

        var (handler, _, _) = CreateHandler(
            course, Guid.NewGuid(), ["Student"], notifier: RecordingNotifier(steps), unitOfWork: unitOfWork);

        var result = await handler.Handle(new EnrollStudentCommand(course.Id), CancellationToken.None);

        Assert.Equal(EnrollStudentError.AlreadyEnrolled, result.Error);
        Assert.Equal(["notify", "save"], steps);
    }

    private static Mock<IEnrollmentNotifier> RecordingNotifier(List<string> steps)
    {
        var notifier = new Mock<IEnrollmentNotifier>();
        notifier
            .Setup(x => x.StudentEnrolledAsync(
                It.IsAny<Course>(), It.IsAny<string?>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .Callback(() => steps.Add("notify"))
            .Returns(Task.CompletedTask);
        return notifier;
    }

    private static Mock<IUnitOfWork> RecordingUnitOfWork(List<string> steps)
    {
        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Callback(() => steps.Add("save"))
            .ReturnsAsync(1);
        return unitOfWork;
    }

    private static Course CreateCourse(CourseStatus status)
    {
        var course = Course.Create(
            "Test course",
            "Test description",
            Guid.NewGuid(),
            Now);

        if (status == CourseStatus.Published)
        {
            course.Publish(Now);
        }
        else if (status == CourseStatus.Archived)
        {
            course.Archive(Now);
        }

        return course;
    }

    private static Course CreatePublishedCourse()
    {
        return CreateCourse(CourseStatus.Published);
    }

    private static (
        EnrollStudentCommandHandler Handler,
        Mock<IEnrollmentRepository> EnrollmentRepository,
        Mock<IUnitOfWork> UnitOfWork)
        CreateHandler(
            Course? course,
            Guid? userId,
            string[] roles,
            Enrollment? existingEnrollment = null,
            bool isAuthenticated = true,
            Mock<IEnrollmentNotifier>? notifier = null,
            Mock<IUnitOfWork>? unitOfWork = null)
    {
        var currentUser = new Mock<ICurrentUser>();

        currentUser.SetupGet(x => x.IsAuthenticated)
            .Returns(isAuthenticated);

        currentUser.SetupGet(x => x.UserId)
            .Returns(userId);

        currentUser.Setup(x => x.IsInRole(It.IsAny<string>()))
            .Returns<string>(role => roles.Contains(role));

        var courseRepository = new Mock<ICourseRepository>();

        courseRepository
            .Setup(x => x.GetByIdAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);

        var enrollmentRepository = new Mock<IEnrollmentRepository>();

        enrollmentRepository
            .Setup(x => x.GetByCourseAndStudentAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingEnrollment);

        enrollmentRepository
            .Setup(x => x.AddAsync(
                It.IsAny<Enrollment>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        if (unitOfWork is null)
        {
            unitOfWork = new Mock<IUnitOfWork>();

            unitOfWork
                .Setup(x => x.SaveChangesAsync(
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);
        }

        var identity = new Mock<IIdentityService>();

        if (userId is not null)
        {
            identity
                .Setup(x => x.FindByIdAsync(userId.Value, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new UserAccount(
                    userId.Value, "ana@example.com", "ana@example.com", "Ana", false, true, null, ["Student"]));
        }

        var handler = new EnrollStudentCommandHandler(
            currentUser.Object,
            courseRepository.Object,
            enrollmentRepository.Object,
            new Mock<ICourseInvitationRepository>().Object,
            new Mock<ICourseSessionRepository>().Object,
            identity.Object,
            (notifier ?? new Mock<IEnrollmentNotifier>()).Object,
            unitOfWork.Object,
            new FixedTimeProvider(Now));

        return (handler, enrollmentRepository, unitOfWork);
    }

    private static void VerifyNotSaved(
        Mock<IEnrollmentRepository> enrollmentRepository,
        Mock<IUnitOfWork> unitOfWork)
    {
        enrollmentRepository.Verify(
            x => x.AddAsync(
                It.IsAny<Enrollment>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        VerifyNotSaved(unitOfWork);
    }

    private static void VerifyNotSaved(Mock<IUnitOfWork> unitOfWork)
    {
        unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now)
        : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}

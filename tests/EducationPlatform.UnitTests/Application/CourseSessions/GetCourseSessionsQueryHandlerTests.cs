
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.CourseSessions.Models;
using EducationPlatform.Application.CourseSessions.UseCases.Queries.GetCourseSessions;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Domain.Entities;
using Moq;

namespace EducationPlatform.UnitTests.Application.CourseSessions;

public sealed class GetCourseSessionsQueryHandlerTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Handle_AdminAccessingAnyCourse_ReturnsSessions()
    {
        var course = CreateCourse(Guid.NewGuid());
        var sessions = CreateSessions(course.Id);

        var (handler, sessionRepository, _) =
            CreateHandler(course, Guid.NewGuid(), ["Admin"], sessions);

        var result = await handler.Handle(
            new GetCourseSessionsQuery(course.Id),
            CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(sessions, result.Sessions);

        VerifySessionsRequested(sessionRepository, course.Id);
    }

    [Fact]
    public async Task Handle_OwnerTeacherAccessingOwnCourse_ReturnsSessions()
    {
        var teacherId = Guid.NewGuid();
        var course = CreateCourse(teacherId);
        var sessions = CreateSessions(course.Id);

        var (handler, sessionRepository, _) =
            CreateHandler(course, teacherId, ["Teacher"], sessions);

        var result = await handler.Handle(
            new GetCourseSessionsQuery(course.Id),
            CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(sessions, result.Sessions);

        VerifySessionsRequested(sessionRepository, course.Id);
    }

    [Fact]
    public async Task Handle_TeacherAccessingAnotherTeachersCourse_ReturnsForbidden()
    {
        var course = CreateCourse(Guid.NewGuid());

        var (handler, sessionRepository, _) =
            CreateHandler(course, Guid.NewGuid(), ["Teacher"]);

        var result = await handler.Handle(
            new GetCourseSessionsQuery(course.Id),
            CancellationToken.None);

        Assert.Equal(GetCourseSessionsError.Forbidden, result.Error);
        VerifySessionsNotRequested(sessionRepository);
    }

    [Fact]
    public async Task Handle_StudentWithActiveEnrollment_ReturnsSessions()
    {
        var studentId = Guid.NewGuid();
        var course = CreateCourse(Guid.NewGuid());
        var sessions = CreateSessions(course.Id);

        var enrollment = Enrollment.Create(
            course.Id,
            studentId,
            Now);

        var (handler, sessionRepository, enrollmentRepository) =
            CreateHandler(course, studentId, ["Student"], sessions, enrollment);

        var result = await handler.Handle(
            new GetCourseSessionsQuery(course.Id),
            CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(sessions, result.Sessions);

        enrollmentRepository.Verify(
            x => x.GetByCourseAndStudentAsync(
                course.Id,
                studentId,
                It.IsAny<CancellationToken>()),
            Times.Once);

        VerifySessionsRequested(sessionRepository, course.Id);
    }

    [Fact]
    public async Task Handle_StudentWithWithdrawnEnrollment_ReturnsForbidden()
    {
        var studentId = Guid.NewGuid();
        var course = CreateCourse(Guid.NewGuid());

        var enrollment = Enrollment.Create(
            course.Id,
            studentId,
            Now);

        enrollment.Withdraw(Now.AddHours(1));

        var (handler, sessionRepository, _) =
            CreateHandler(course, studentId, ["Student"], enrollment: enrollment);

        var result = await handler.Handle(
            new GetCourseSessionsQuery(course.Id),
            CancellationToken.None);

        Assert.Equal(GetCourseSessionsError.Forbidden, result.Error);
        VerifySessionsNotRequested(sessionRepository);
    }

    [Fact]
    public async Task Handle_StudentWithoutEnrollment_ReturnsForbidden()
    {
        var course = CreateCourse(Guid.NewGuid());

        var (handler, sessionRepository, _) =
            CreateHandler(course, Guid.NewGuid(), ["Student"]);

        var result = await handler.Handle(
            new GetCourseSessionsQuery(course.Id),
            CancellationToken.None);

        Assert.Equal(GetCourseSessionsError.Forbidden, result.Error);
        VerifySessionsNotRequested(sessionRepository);
    }

    [Fact]
    public async Task Handle_UnauthenticatedUser_ReturnsForbidden()
    {
        var course = CreateCourse(Guid.NewGuid());

        var (handler, sessionRepository, _) =
            CreateHandler(
                course,
                null,
                [],
                isAuthenticated: false);

        var result = await handler.Handle(
            new GetCourseSessionsQuery(course.Id),
            CancellationToken.None);

        Assert.Equal(GetCourseSessionsError.Forbidden, result.Error);
        VerifySessionsNotRequested(sessionRepository);
    }

    [Fact]
    public async Task Handle_CourseDoesNotExist_ReturnsCourseNotFound()
    {
        var (handler, sessionRepository, _) =
            CreateHandler(null, Guid.NewGuid(), ["Admin"]);

        var result = await handler.Handle(
            new GetCourseSessionsQuery(Guid.NewGuid()),
            CancellationToken.None);

        Assert.Equal(GetCourseSessionsError.CourseNotFound, result.Error);
        VerifySessionsNotRequested(sessionRepository);
    }

    [Fact]
    public async Task Handle_ArchivedCourse_AdminCanStillAccessSessions()
    {
        var course = CreateCourse(Guid.NewGuid());
        course.Archive(Now);

        var sessions = CreateSessions(course.Id);

        var (handler, sessionRepository, _) =
            CreateHandler(course, Guid.NewGuid(), ["Admin"], sessions);

        var result = await handler.Handle(
            new GetCourseSessionsQuery(course.Id),
            CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(sessions, result.Sessions);

        VerifySessionsRequested(sessionRepository, course.Id);
    }

    [Fact]
    public async Task Handle_AuthorizedUserWithNoSessions_ReturnsEmptyCollection()
    {
        var course = CreateCourse(Guid.NewGuid());

        var (handler, sessionRepository, _) =
            CreateHandler(course, Guid.NewGuid(), ["Admin"], []);

        var result = await handler.Handle(
            new GetCourseSessionsQuery(course.Id),
            CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.NotNull(result.Sessions);
        Assert.Empty(result.Sessions);

        VerifySessionsRequested(sessionRepository, course.Id);
    }

    [Fact]
    public async Task Handle_UserWithoutSupportedRole_ReturnsForbidden()
    {
        var course = CreateCourse(Guid.NewGuid());

        var (handler, sessionRepository, _) =
            CreateHandler(course, Guid.NewGuid(), ["Other"]);

        var result = await handler.Handle(
            new GetCourseSessionsQuery(course.Id),
            CancellationToken.None);

        Assert.Equal(GetCourseSessionsError.Forbidden, result.Error);
        VerifySessionsNotRequested(sessionRepository);
    }

    [Fact]
    public async Task Handle_SessionNotStarted_HasNoClassroom()
    {
        // 017 data-model.md "Course session list item": ClassroomId is null before the start.
        var course = CreateCourse(Guid.NewGuid());
        var sessions = CreateSessions(course.Id);
        var (handler, _, _) = CreateHandler(course, Guid.NewGuid(), ["Admin"], sessions);

        var result = await handler.Handle(new GetCourseSessionsQuery(course.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.All(sessions, session => Assert.Null(result.ClassroomOf(session.Id)));
    }

    [Fact]
    public async Task Handle_StartedSessions_CarryTheirClassroomAndWhetherItHasChat()
    {
        // 017: Live and Completed sessions have a classroom; HasChat only when a message exists.
        var course = CreateCourse(Guid.NewGuid());
        var sessions = CreateSessions(course.Id);
        var liveClassroomId = Guid.NewGuid();
        var completedClassroomId = Guid.NewGuid();
        var (handler, sessionRepository, _) = CreateHandler(course, Guid.NewGuid(), ["Admin"], sessions);
        sessionRepository
            .Setup(x => x.GetClassroomSummariesAsync(course.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                new SessionClassroomSummary(sessions[0].Id, liveClassroomId, HasChat: false),
                new SessionClassroomSummary(sessions[1].Id, completedClassroomId, HasChat: true)
            ]);

        var result = await handler.Handle(new GetCourseSessionsQuery(course.Id), CancellationToken.None);

        Assert.Equal(liveClassroomId, result.ClassroomOf(sessions[0].Id)!.ClassroomId);
        Assert.False(result.ClassroomOf(sessions[0].Id)!.HasChat);
        Assert.Equal(completedClassroomId, result.ClassroomOf(sessions[1].Id)!.ClassroomId);
        Assert.True(result.ClassroomOf(sessions[1].Id)!.HasChat);
    }

    [Fact]
    public async Task Handle_Forbidden_DoesNotReadClassrooms()
    {
        var course = CreateCourse(Guid.NewGuid());
        var (handler, sessionRepository, _) = CreateHandler(course, Guid.NewGuid(), ["Teacher"]);

        var result = await handler.Handle(new GetCourseSessionsQuery(course.Id), CancellationToken.None);

        Assert.False(result.Succeeded);
        sessionRepository.Verify(
            x => x.GetClassroomSummariesAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static Course CreateCourse(Guid teacherId)
    {
        return Course.Create(
            "Test course",
            "Description",
            teacherId,
            Now);
    }

    private static List<CourseSession> CreateSessions(Guid courseId)
    {
        return
        [
            CourseSession.Create(
                courseId,
                "Session 1",
                null,
                Now.AddDays(1),
                Now.AddDays(1).AddHours(1),
                Now),

            CourseSession.Create(
                courseId,
                "Session 2",
                null,
                Now.AddDays(2),
                Now.AddDays(2).AddHours(1),
                Now)
        ];
    }

    private static (
        GetCourseSessionsQueryHandler Handler,
        Mock<ICourseSessionRepository> SessionRepository,
        Mock<IEnrollmentRepository> EnrollmentRepository)
        CreateHandler(
            Course? course,
            Guid? userId,
            string[] roles,
            IReadOnlyList<CourseSession>? sessions = null,
            Enrollment? enrollment = null,
            bool isAuthenticated = true)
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

        var sessionRepository = new Mock<ICourseSessionRepository>();

        sessionRepository
            .Setup(x => x.GetByCourseAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(sessions ?? []);

        sessionRepository
            .Setup(x => x.GetClassroomSummariesAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var enrollmentRepository = new Mock<IEnrollmentRepository>();

        enrollmentRepository
            .Setup(x => x.GetByCourseAndStudentAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(enrollment);

        var handler = new GetCourseSessionsQueryHandler(
            currentUser.Object,
            courseRepository.Object,
            sessionRepository.Object,
            enrollmentRepository.Object);

        return (handler, sessionRepository, enrollmentRepository);
    }

    private static void VerifySessionsRequested(
        Mock<ICourseSessionRepository> repository,
        Guid courseId)
    {
        repository.Verify(
            x => x.GetByCourseAsync(
                courseId,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static void VerifySessionsNotRequested(
        Mock<ICourseSessionRepository> repository)
    {
        repository.Verify(
            x => x.GetByCourseAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }
}

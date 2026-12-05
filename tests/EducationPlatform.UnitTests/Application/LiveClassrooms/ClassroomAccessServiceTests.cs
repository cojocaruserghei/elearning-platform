using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Access;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Domain.Entities;
using Moq;

namespace EducationPlatform.UnitTests.Application.LiveClassrooms;

public sealed class ClassroomAccessServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    private readonly Guid teacherId = Guid.NewGuid();
    private readonly Guid userId = Guid.NewGuid();
    private readonly Mock<ICurrentUser> currentUser = new();
    private readonly Mock<ILiveClassroomRepository> classrooms = new();
    private readonly Mock<ICourseSessionRepository> sessions = new();
    private readonly Mock<ICourseRepository> courses = new();
    private readonly Mock<IEnrollmentRepository> enrollments = new();
    private readonly Course course;
    private readonly CourseSession session;
    private readonly LiveClassroom classroom;

    public ClassroomAccessServiceTests()
    {
        course = Course.Create("Algebra", null, teacherId, Now.AddDays(-30));
        session = CourseSession.Create(course.Id, "Lesson 1", null, Now, Now.AddHours(1), Now.AddDays(-1));
        classroom = LiveClassroom.Create(session.Id, Now);
        classrooms.Setup(r => r.GetByIdAsync(classroom.Id, It.IsAny<CancellationToken>())).ReturnsAsync(classroom);
        sessions.Setup(r => r.GetByIdAsync(session.Id, It.IsAny<CancellationToken>())).ReturnsAsync(session);
        courses.Setup(r => r.GetByIdAsync(course.Id, It.IsAny<CancellationToken>())).ReturnsAsync(course);
    }

    [Fact]
    public async Task CheckAsync_Admin_IsModerator()
    {
        AuthenticateAs(userId, "Admin");

        var access = await AllowedAsync();

        Assert.True(access.IsModerator);
        Assert.Equal(userId, access.UserId);
        Assert.Same(classroom, access.Classroom);
        Assert.Same(session, access.Session);
        Assert.Same(course, access.Course);
    }

    [Fact]
    public async Task CheckAsync_CoursesTeacher_IsModerator()
    {
        AuthenticateAs(teacherId, "Teacher");

        Assert.True((await AllowedAsync()).IsModerator);
    }

    [Fact]
    public async Task CheckAsync_ActivelyEnrolledStudent_IsParticipant()
    {
        AuthenticateAs(userId, "Student");
        Enroll();

        Assert.False((await AllowedAsync()).IsModerator);
    }

    [Fact]
    public async Task CheckAsync_TeacherOfAnotherCourse_IsForbiddenEvenWithTheStudentRole()
    {
        AuthenticateAs(userId, "Teacher", "Student");
        Enroll();

        await AssertRefusedAsync(ClassroomAccessError.Forbidden);
    }

    [Fact]
    public async Task CheckAsync_WithdrawnStudent_IsForbidden()
    {
        AuthenticateAs(userId, "Student");
        Enroll().Withdraw(Now);

        await AssertRefusedAsync(ClassroomAccessError.Forbidden);
    }

    [Fact]
    public async Task CheckAsync_StudentNotEnrolled_IsForbidden()
    {
        AuthenticateAs(userId, "Student");

        await AssertRefusedAsync(ClassroomAccessError.Forbidden);
    }

    [Fact]
    public async Task CheckAsync_NoKnownRole_IsForbidden()
    {
        AuthenticateAs(userId, "Guest");

        await AssertRefusedAsync(ClassroomAccessError.Forbidden);
    }

    [Fact]
    public async Task CheckAsync_Unauthenticated_IsForbidden()
    {
        currentUser.SetupGet(u => u.IsAuthenticated).Returns(false);

        await AssertRefusedAsync(ClassroomAccessError.Forbidden);
    }

    [Fact]
    public async Task CheckAsync_MissingClassroom_IsNotFound()
    {
        AuthenticateAs(userId, "Admin");

        var result = await CreateService().CheckAsync(Guid.NewGuid());

        Assert.Equal(ClassroomAccessError.NotFound, result.Error);
    }

    [Fact]
    public async Task CheckAsync_MissingSessionOrCourse_IsNotFound()
    {
        AuthenticateAs(userId, "Admin");
        courses.Setup(r => r.GetByIdAsync(course.Id, It.IsAny<CancellationToken>())).ReturnsAsync((Course?)null);

        await AssertRefusedAsync(ClassroomAccessError.NotFound);

        sessions.Setup(r => r.GetByIdAsync(session.Id, It.IsAny<CancellationToken>())).ReturnsAsync((CourseSession?)null);

        await AssertRefusedAsync(ClassroomAccessError.NotFound);
    }

    [Fact]
    public async Task CheckAsync_ClosedClassroom_IsStillAllowed()
    {
        // Callers decide about the status (004 FR-015).
        AuthenticateAs(userId, "Admin");
        classroom.Close(Now);

        await AllowedAsync();
    }

    private Enrollment Enroll()
    {
        var enrollment = Enrollment.Create(course.Id, userId, Now.AddDays(-3));
        enrollments
            .Setup(r => r.GetByCourseAndStudentAsync(course.Id, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(enrollment);
        return enrollment;
    }

    private async Task<ClassroomAccess> AllowedAsync()
    {
        var result = await CreateService().CheckAsync(classroom.Id);

        Assert.True(result.Succeeded);
        Assert.Null(result.Error);
        return result.Access!;
    }

    private async Task AssertRefusedAsync(ClassroomAccessError error)
    {
        var result = await CreateService().CheckAsync(classroom.Id);

        Assert.False(result.Succeeded);
        Assert.Equal(error, result.Error);
        Assert.Null(result.Access);
    }

    private ClassroomAccessService CreateService() =>
        new(currentUser.Object, classrooms.Object, sessions.Object, courses.Object, enrollments.Object);

    private void AuthenticateAs(Guid id, params string[] roles)
    {
        currentUser.SetupGet(u => u.IsAuthenticated).Returns(true);
        currentUser.SetupGet(u => u.UserId).Returns(id);
        currentUser.Setup(u => u.IsInRole(It.IsAny<string>())).Returns<string>(roles.Contains);
    }
}

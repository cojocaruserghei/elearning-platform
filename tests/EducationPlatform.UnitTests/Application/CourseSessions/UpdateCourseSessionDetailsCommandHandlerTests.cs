using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.CourseSessions.UseCases.Commands.UpdateCourseSessionDetails;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Domain.Entities;
using Moq;

namespace EducationPlatform.UnitTests.Application.CourseSessions;

public sealed class UpdateCourseSessionDetailsCommandHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    private readonly Guid teacherId = Guid.NewGuid();
    private readonly Mock<ICurrentUser> currentUser = new();
    private readonly Mock<ICourseRepository> courseRepository = new();
    private readonly Mock<ICourseSessionRepository> sessionRepository = new();
    private readonly Mock<IUnitOfWork> unitOfWork = new();
    private readonly Mock<TimeProvider> timeProvider = new();

    public UpdateCourseSessionDetailsCommandHandlerTests()
    {
        timeProvider.Setup(provider => provider.GetUtcNow()).Returns(Now);
        AuthenticateAs(teacherId, "Teacher");
    }

    [Fact]
    public async Task Handle_ScheduledSessionOfOwnCourse_SavesTrimmedDetails()
    {
        // Arrange
        var (course, session) = ArrangeScheduledSession();

        // Act
        var result = await CreateHandler().Handle(
            new UpdateCourseSessionDetailsCommand(course.Id, session.Id, "  Fractions  ", "  Bring paper  "),
            CancellationToken.None);

        // Assert
        Assert.True(result.Succeeded);
        Assert.Null(result.Error);
        Assert.Equal("Fractions", session.Title);
        Assert.Equal("Bring paper", session.Description);
        Assert.Equal(Now, session.UpdatedAt);
        unitOfWork.Verify(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_AdminOfAnotherTeachersCourse_Succeeds()
    {
        var (course, session) = ArrangeScheduledSession();
        AuthenticateAs(Guid.NewGuid(), "Admin");

        var result = await CreateHandler().Handle(Command(course.Id, session.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task Handle_Unauthenticated_ReturnsForbidden()
    {
        var (course, session) = ArrangeScheduledSession();
        currentUser.SetupGet(user => user.IsAuthenticated).Returns(false);

        await AssertFailsWith(UpdateCourseSessionDetailsError.Forbidden, course.Id, session.Id);
    }

    [Fact]
    public async Task Handle_CourseMissing_ReturnsCourseNotFound()
    {
        await AssertFailsWith(UpdateCourseSessionDetailsError.CourseNotFound, Guid.NewGuid(), Guid.NewGuid());
    }

    [Theory]
    [InlineData("Teacher")]
    [InlineData("Student")]
    public async Task Handle_NotOwnerOrAdmin_ReturnsForbidden(string role)
    {
        var (course, session) = ArrangeScheduledSession();
        AuthenticateAs(Guid.NewGuid(), role);

        await AssertFailsWith(UpdateCourseSessionDetailsError.Forbidden, course.Id, session.Id);
    }

    [Fact]
    public async Task Handle_SessionMissing_ReturnsSessionNotFound()
    {
        var course = ArrangeCourse();

        await AssertFailsWith(UpdateCourseSessionDetailsError.SessionNotFound, course.Id, Guid.NewGuid());
    }

    [Fact]
    public async Task Handle_SessionOfAnotherCourse_ReturnsSessionDoesNotBelongToCourse()
    {
        var course = ArrangeCourse();
        var otherSession = ArrangeSession(Guid.NewGuid());

        await AssertFailsWith(UpdateCourseSessionDetailsError.SessionDoesNotBelongToCourse, course.Id, otherSession.Id);
        Assert.Equal("Lesson 1", otherSession.Title);
    }

    [Fact]
    public async Task Handle_CompletedSession_ReturnsSessionCannotBeUpdated()
    {
        var (course, session) = ArrangeScheduledSession();
        session.Start(Now.AddMinutes(-30));
        session.Complete(Now);

        await AssertFailsWith(UpdateCourseSessionDetailsError.SessionCannotBeUpdated, course.Id, session.Id);
    }

    private static UpdateCourseSessionDetailsCommand Command(Guid courseId, Guid sessionId) =>
        new(courseId, sessionId, "Fractions", null);

    private async Task AssertFailsWith(UpdateCourseSessionDetailsError error, Guid courseId, Guid sessionId)
    {
        var result = await CreateHandler().Handle(Command(courseId, sessionId), CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(error, result.Error);
        unitOfWork.Verify(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    private UpdateCourseSessionDetailsCommandHandler CreateHandler() =>
        new(currentUser.Object, courseRepository.Object, sessionRepository.Object, unitOfWork.Object, timeProvider.Object);

    private void AuthenticateAs(Guid userId, string role)
    {
        currentUser.SetupGet(user => user.IsAuthenticated).Returns(true);
        currentUser.SetupGet(user => user.UserId).Returns(userId);
        currentUser.Setup(user => user.IsInRole(It.IsAny<string>())).Returns<string>(r => r == role);
    }

    private Course ArrangeCourse()
    {
        var course = Course.Create("Algebra", null, teacherId, Now.AddDays(-30));
        courseRepository
            .Setup(repository => repository.GetByIdAsync(course.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);
        return course;
    }

    private (Course Course, CourseSession Session) ArrangeScheduledSession()
    {
        var course = ArrangeCourse();
        return (course, ArrangeSession(course.Id));
    }

    private CourseSession ArrangeSession(Guid courseId)
    {
        var session = CourseSession.Create(courseId, "Lesson 1", null, Now.AddMinutes(10), Now.AddMinutes(70), Now.AddDays(-7));
        sessionRepository
            .Setup(repository => repository.GetByIdAsync(session.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(session);
        return session;
    }
}

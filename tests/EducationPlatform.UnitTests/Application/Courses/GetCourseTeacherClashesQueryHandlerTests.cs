using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Models;
using EducationPlatform.Application.Courses.UseCases.Queries.GetCourseTeacherClashes;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.Courses;

public sealed class GetCourseTeacherClashesQueryHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);

    private readonly Mock<ICurrentUser> _currentUser = new();
    private readonly Mock<ICourseRepository> _courses = new();
    private readonly Mock<ICourseSessionRepository> _sessions = new();
    private readonly Mock<ITeacherValidator> _teachers = new();
    private readonly GetCourseTeacherClashesQueryHandler _handler;
    private readonly Course _course = Course.Create("Algebra", null, Guid.NewGuid(), Now.AddDays(-5));

    public GetCourseTeacherClashesQueryHandlerTests()
    {
        _courses.Setup(x => x.GetByIdAsync(_course.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_course);

        _handler = new GetCourseTeacherClashesQueryHandler(
            _currentUser.Object,
            _courses.Object,
            _sessions.Object,
            _teachers.Object,
            new FixedTimeProvider(Now));
    }

    [Fact]
    public async Task Handle_Admin_ReturnsTheRepositoryClashesForNow()
    {
        var teacherId = Guid.NewGuid();
        SetupUser("Admin");
        _teachers.Setup(x => x.IsActiveTeacherAsync(teacherId, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var clash = new TeacherClash(
            new ClashSession(Guid.NewGuid(), "Week 3", Now.AddDays(1), Now.AddDays(1).AddHours(1)),
            new ClashSession(Guid.NewGuid(), "Lab 2", Now.AddDays(1).AddMinutes(30), Now.AddDays(1).AddHours(2)),
            CourseSessionStatus.Scheduled,
            Guid.NewGuid(),
            "Physics");

        _sessions
            .Setup(x => x.GetTeacherClashesAsync(_course.Id, teacherId, Now, It.IsAny<CancellationToken>()))
            .ReturnsAsync([clash]);

        var result = await _handler.Handle(new GetCourseTeacherClashesQuery(_course.Id, teacherId), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Same(clash, Assert.Single(result.Items!));
    }

    [Theory]
    [InlineData("Teacher")]
    [InlineData("Student")]
    public async Task Handle_NotAdmin_ReturnsForbidden(string role)
    {
        SetupUser(role);

        var result = await _handler.Handle(new GetCourseTeacherClashesQuery(_course.Id, Guid.NewGuid()), CancellationToken.None);

        Assert.Equal(GetCourseTeacherClashesError.Forbidden, result.Error);
        VerifyNoClashQuery();
    }

    [Fact]
    public async Task Handle_MissingCourse_ReturnsNotFound()
    {
        SetupUser("Admin");

        var result = await _handler.Handle(new GetCourseTeacherClashesQuery(Guid.NewGuid(), Guid.NewGuid()), CancellationToken.None);

        Assert.Equal(GetCourseTeacherClashesError.NotFound, result.Error);
        VerifyNoClashQuery();
    }

    [Fact]
    public async Task Handle_NotAnActiveTeacher_ReturnsInvalidTeacher()
    {
        SetupUser("Admin");
        _teachers.Setup(x => x.IsActiveTeacherAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var result = await _handler.Handle(new GetCourseTeacherClashesQuery(_course.Id, Guid.NewGuid()), CancellationToken.None);

        Assert.Equal(GetCourseTeacherClashesError.InvalidTeacher, result.Error);
        VerifyNoClashQuery();
    }

    [Fact]
    public void Validator_RejectsEmptyIds()
    {
        var validator = new GetCourseTeacherClashesQueryValidator();

        Assert.False(validator.Validate(new GetCourseTeacherClashesQuery(_course.Id, Guid.Empty)).IsValid);
        Assert.False(validator.Validate(new GetCourseTeacherClashesQuery(Guid.Empty, Guid.NewGuid())).IsValid);
        Assert.True(validator.Validate(new GetCourseTeacherClashesQuery(_course.Id, Guid.NewGuid())).IsValid);
    }

    private void SetupUser(string role)
    {
        _currentUser.Setup(x => x.IsAuthenticated).Returns(true);
        _currentUser.Setup(x => x.UserId).Returns(Guid.NewGuid());
        _currentUser.Setup(x => x.IsInRole(It.IsAny<string>())).Returns<string>(r => r == role);
    }

    private void VerifyNoClashQuery() =>
        _sessions.Verify(
            x => x.GetTeacherClashesAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()),
            Times.Never);

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}

using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.UseCases.Queries.GetCourseTeacherChanges;
using EducationPlatform.Domain.Entities;
using Moq;

namespace EducationPlatform.UnitTests.Application.Courses;

public sealed class GetCourseTeacherChangesQueryHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);

    private readonly Mock<ICurrentUser> _currentUser = new();
    private readonly Mock<ICourseRepository> _courses = new();
    private readonly Mock<ICourseTeacherChangeRepository> _changes = new();
    private readonly Mock<IUserProfileRepository> _profiles = new();
    private readonly GetCourseTeacherChangesQueryHandler _handler;
    private readonly Course _course = Course.Create("Algebra", null, Guid.NewGuid(), Now.AddDays(-5));

    public GetCourseTeacherChangesQueryHandlerTests()
    {
        _courses.Setup(x => x.GetByIdAsync(_course.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_course);

        _handler = new GetCourseTeacherChangesQueryHandler(
            _currentUser.Object,
            _courses.Object,
            _changes.Object,
            _profiles.Object);
    }

    [Fact]
    public async Task Handle_Admin_ReturnsEntriesInRepositoryOrderWithNames()
    {
        SetupUser("Admin");
        var admin = Guid.NewGuid();
        var teacherA = Guid.NewGuid();
        var teacherB = Guid.NewGuid();
        var teacherC = Guid.NewGuid();
        var newest = CourseTeacherChange.Create(_course.Id, admin, teacherB, teacherC, Now);
        var oldest = CourseTeacherChange.Create(_course.Id, admin, teacherA, teacherB, Now.AddDays(-1));

        _changes.Setup(x => x.ListByCourseAsync(_course.Id, It.IsAny<CancellationToken>())).ReturnsAsync([newest, oldest]);
        _profiles
            .Setup(x => x.GetDisplayNamesAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, string> { [admin] = "Admin One", [teacherA] = "Teacher A", [teacherB] = " " });

        var result = await _handler.Handle(new GetCourseTeacherChangesQuery(_course.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Collection(
            result.Items!,
            first =>
            {
                Assert.Equal(newest.Id, first.Id);
                Assert.Equal("Admin One", first.ChangedBy.DisplayName);
                Assert.Null(first.PreviousTeacher.DisplayName);
                Assert.Equal(teacherC, first.NewTeacher.Id);
                Assert.Null(first.NewTeacher.DisplayName);
            },
            second =>
            {
                Assert.Equal(oldest.Id, second.Id);
                Assert.Equal("Teacher A", second.PreviousTeacher.DisplayName);
            });

        _profiles.Verify(
            x => x.GetDisplayNamesAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData("Teacher")]
    [InlineData("Student")]
    public async Task Handle_NotAdmin_ReturnsForbidden(string role)
    {
        SetupUser(role);

        var result = await _handler.Handle(new GetCourseTeacherChangesQuery(_course.Id), CancellationToken.None);

        Assert.Equal(GetCourseTeacherChangesError.Forbidden, result.Error);
    }

    [Fact]
    public async Task Handle_MissingCourse_ReturnsNotFound()
    {
        SetupUser("Admin");

        var result = await _handler.Handle(new GetCourseTeacherChangesQuery(Guid.NewGuid()), CancellationToken.None);

        Assert.Equal(GetCourseTeacherChangesError.NotFound, result.Error);
    }

    private void SetupUser(string role)
    {
        _currentUser.Setup(x => x.IsAuthenticated).Returns(true);
        _currentUser.Setup(x => x.UserId).Returns(Guid.NewGuid());
        _currentUser.Setup(x => x.IsInRole(It.IsAny<string>())).Returns<string>(r => r == role);
    }
}

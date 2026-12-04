using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.UseCases.Queries.GetCourses;
using EducationPlatform.Domain.Entities;
using Moq;

namespace EducationPlatform.UnitTests.Application.Courses;

public sealed class GetCoursesQueryHandlerTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly Mock<ICurrentUser> _currentUser = new();
    private readonly Mock<ICourseRepository> _courseRepository = new();

    private readonly GetCoursesQueryHandler _handler;

    public GetCoursesQueryHandlerTests()
    {
        _handler = new GetCoursesQueryHandler(
            _currentUser.Object,
            _courseRepository.Object);
    }

    [Fact]
    public async Task Handle_Admin_RequestsEveryCourseWithoutFilters()
    {
        // Arrange
        var course = CreateCourse();

        SetupAuthenticatedUser(Guid.NewGuid(), "Admin");
        SetupPage(teacherId: null, visibleToStudentId: null, [course], totalCount: 1);

        // Act
        var result = await _handler.Handle(new GetCoursesQuery(), CancellationToken.None);

        // Assert
        Assert.Same(course, Assert.Single(result.Items));
        Assert.Equal(1, result.TotalCount);
        VerifyPageRequested(teacherId: null, visibleToStudentId: null);
    }

    [Fact]
    public async Task Handle_UserWhoIsAdminAndTeacher_IsTreatedAsAdmin()
    {
        // Arrange
        var userId = Guid.NewGuid();

        SetupAuthenticatedUser(userId, "Admin", "Teacher");
        SetupPage(teacherId: null, visibleToStudentId: null, [], totalCount: 0);

        // Act
        await _handler.Handle(new GetCoursesQuery(), CancellationToken.None);

        // Assert
        VerifyPageRequested(teacherId: null, visibleToStudentId: null);
    }

    [Fact]
    public async Task Handle_Teacher_RequestsOwnCoursesInEveryStatus()
    {
        // Arrange
        var teacherId = Guid.NewGuid();

        SetupAuthenticatedUser(teacherId, "Teacher");
        SetupPage(teacherId: teacherId, visibleToStudentId: null, [], totalCount: 0);

        // Act
        await _handler.Handle(new GetCoursesQuery(), CancellationToken.None);

        // Assert
        VerifyPageRequested(teacherId: teacherId, visibleToStudentId: null);
    }

    [Fact]
    public async Task Handle_Student_RequestsCoursesVisibleToThatStudent()
    {
        // Arrange
        var studentId = Guid.NewGuid();

        SetupAuthenticatedUser(studentId, "Student");
        SetupPage(teacherId: null, visibleToStudentId: studentId, [], totalCount: 0);

        // Act
        await _handler.Handle(new GetCoursesQuery(), CancellationToken.None);

        // Assert
        VerifyPageRequested(teacherId: null, visibleToStudentId: studentId);
    }

    [Fact]
    public async Task Handle_UserWithNoRecognizedRole_ReturnsEmptyPageWithoutQuerying()
    {
        // Arrange
        SetupAuthenticatedUser(Guid.NewGuid());

        // Act
        var result = await _handler.Handle(new GetCoursesQuery(3, 20), CancellationToken.None);

        // Assert
        AssertEmptyPage(result, pageNumber: 3, pageSize: 20);
    }

    [Fact]
    public async Task Handle_UnauthenticatedUser_ReturnsEmptyPageWithoutQuerying()
    {
        // Arrange
        _currentUser.Setup(x => x.IsAuthenticated).Returns(false);
        _currentUser.Setup(x => x.UserId).Returns((Guid?)null);

        // Act
        var result = await _handler.Handle(new GetCoursesQuery(), CancellationToken.None);

        // Assert
        AssertEmptyPage(result, pageNumber: 1, pageSize: 10);
    }

    [Theory]
    [InlineData(0, 10, 0)]
    [InlineData(10, 10, 1)]
    [InlineData(21, 10, 3)]
    [InlineData(5, 100, 1)]
    public async Task Handle_TotalPages_RoundsUp(int totalCount, int pageSize, int expectedTotalPages)
    {
        // Arrange
        SetupAuthenticatedUser(Guid.NewGuid(), "Admin");

        _courseRepository
            .Setup(x => x.GetPageAsync(
                It.IsAny<Guid?>(),
                It.IsAny<Guid?>(),
                2,
                pageSize,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(((IReadOnlyList<Course>)[], totalCount));

        // Act
        var result = await _handler.Handle(
            new GetCoursesQuery(2, pageSize),
            CancellationToken.None);

        // Assert
        Assert.Equal(totalCount, result.TotalCount);
        Assert.Equal(2, result.PageNumber);
        Assert.Equal(pageSize, result.PageSize);
        Assert.Equal(expectedTotalPages, result.TotalPages);
    }

    private static Course CreateCourse()
    {
        return Course.Create("Test Course", null, Guid.NewGuid(), Now);
    }

    private void SetupAuthenticatedUser(Guid userId, params string[] roles)
    {
        _currentUser.Setup(x => x.IsAuthenticated).Returns(true);
        _currentUser.Setup(x => x.UserId).Returns(userId);

        foreach (var role in roles)
        {
            _currentUser.Setup(x => x.IsInRole(role)).Returns(true);
        }
    }

    private void SetupPage(
        Guid? teacherId,
        Guid? visibleToStudentId,
        IReadOnlyList<Course> items,
        int totalCount)
    {
        _courseRepository
            .Setup(x => x.GetPageAsync(
                teacherId,
                visibleToStudentId,
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((items, totalCount));
    }

    private void VerifyPageRequested(Guid? teacherId, Guid? visibleToStudentId)
    {
        _courseRepository.Verify(
            x => x.GetPageAsync(
                teacherId,
                visibleToStudentId,
                1,
                10,
                It.IsAny<CancellationToken>()),
            Times.Once());
    }

    private void AssertEmptyPage(GetCoursesResult result, int pageNumber, int pageSize)
    {
        Assert.Empty(result.Items);
        Assert.Equal(0, result.TotalCount);
        Assert.Equal(pageNumber, result.PageNumber);
        Assert.Equal(pageSize, result.PageSize);
        Assert.Equal(0, result.TotalPages);

        _courseRepository.Verify(
            x => x.GetPageAsync(
                It.IsAny<Guid?>(),
                It.IsAny<Guid?>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Never());
    }
}

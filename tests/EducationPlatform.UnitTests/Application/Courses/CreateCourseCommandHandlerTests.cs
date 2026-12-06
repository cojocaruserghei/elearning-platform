using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.UseCases.Commands.CreateCourse;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.Courses;

public sealed class CreateCourseCommandHandlerTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private readonly Mock<ICourseRepository> _courseRepository = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private Course? _addedCourse;

    public CreateCourseCommandHandlerTests()
    {
        _courseRepository
            .Setup(repository => repository.AddAsync(
                It.IsAny<Course>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask)
            .Callback<Course, CancellationToken>(
                (course, _) => _addedCourse = course);
    }

    [Fact]
    public async Task Handle_WhenAdminCreatesCourse_ShouldUseSpecifiedTeacher()
    {
        // Arrange
        var teacherId = Guid.NewGuid();
        var handler = CreateHandler(
            new FakeCurrentUser(Guid.NewGuid(), true, ["Admin"]));

        // Act
        var result = await handler.Handle(
            new CreateCourseCommand("Advanced C#", null, teacherId),
            CancellationToken.None);

        // Assert
        Assert.True(result.Succeeded);
        Assert.Null(result.Error);
        Assert.NotNull(result.Course);
        Assert.Equal(teacherId, result.Course.TeacherId);
        Assert.Equal(CourseStatus.Draft, result.Course.Status);
        Assert.Same(result.Course, _addedCourse);
        Assert.True(_unitOfWork.SaveChangesCalled);
    }

    [Fact]
    public async Task Handle_WhenTeacherCreatesCourse_ShouldCreateCourseForCurrentUser()
    {
        // Arrange
        var teacherId = Guid.NewGuid();
        var handler = CreateHandler(
            new FakeCurrentUser(teacherId, true, ["Teacher"]));

        // Act
        var result = await handler.Handle(
            new CreateCourseCommand("C# Fundamentals", "Introduction to C#", null),
            CancellationToken.None);

        // Assert
        Assert.True(result.Succeeded);
        Assert.NotNull(result.Course);
        Assert.Equal("C# Fundamentals", result.Course.Title);
        Assert.Equal(teacherId, result.Course.TeacherId);
        Assert.Equal(Now, result.Course.CreatedAt);
        Assert.Same(result.Course, _addedCourse);
        Assert.True(_unitOfWork.SaveChangesCalled);
    }

    [Fact]
    public async Task Handle_WhenUserIsNotAuthenticated_ShouldReturnForbidden()
    {
        // Arrange
        var handler = CreateHandler(
            new FakeCurrentUser(null, false, []));

        // Act
        var result = await handler.Handle(
            new CreateCourseCommand("C# Fundamentals", null, null),
            CancellationToken.None);

        // Assert
        AssertFailedWithoutSaving(result, CreateCourseError.Forbidden);
    }

    [Theory]
    [InlineData("Student")]
    [InlineData("Unknown")]
    public async Task Handle_WhenUserIsNeitherAdminNorTeacher_ShouldReturnForbidden(
        string role)
    {
        // Arrange
        var handler = CreateHandler(
            new FakeCurrentUser(Guid.NewGuid(), true, [role]));

        // Act
        var result = await handler.Handle(
            new CreateCourseCommand("C# Fundamentals", null, null),
            CancellationToken.None);

        // Assert
        AssertFailedWithoutSaving(result, CreateCourseError.Forbidden);
    }

    [Fact]
    public async Task Handle_WhenAdminOmitsTeacherId_ShouldReturnTeacherRequired()
    {
        // Arrange
        var handler = CreateHandler(
            new FakeCurrentUser(Guid.NewGuid(), true, ["Admin"]));

        // Act
        var result = await handler.Handle(
            new CreateCourseCommand("C# Fundamentals", null, null),
            CancellationToken.None);

        // Assert
        AssertFailedWithoutSaving(result, CreateCourseError.TeacherRequired);
    }

    [Fact]
    public async Task Handle_WhenAdminSendsEmptyTeacherId_ShouldReturnTeacherRequired()
    {
        // Arrange
        var handler = CreateHandler(
            new FakeCurrentUser(Guid.NewGuid(), true, ["Admin"]));

        // Act
        var result = await handler.Handle(
            new CreateCourseCommand("C# Fundamentals", null, Guid.Empty),
            CancellationToken.None);

        // Assert
        AssertFailedWithoutSaving(result, CreateCourseError.TeacherRequired);
    }

    [Fact]
    public async Task Handle_WhenTeacherSendsAnotherTeacherId_ShouldReturnTeacherAssignmentNotAllowed()
    {
        // Arrange
        var handler = CreateHandler(
            new FakeCurrentUser(Guid.NewGuid(), true, ["Teacher"]));

        // Act
        var result = await handler.Handle(
            new CreateCourseCommand("C# Fundamentals", null, Guid.NewGuid()),
            CancellationToken.None);

        // Assert
        AssertFailedWithoutSaving(
            result,
            CreateCourseError.TeacherAssignmentNotAllowed);
    }

    [Fact]
    public async Task Handle_WhenTeacherSendsOwnTeacherId_ShouldReturnTeacherAssignmentNotAllowed()
    {
        // Arrange
        var teacherId = Guid.NewGuid();
        var handler = CreateHandler(
            new FakeCurrentUser(teacherId, true, ["Teacher"]));

        // Act
        var result = await handler.Handle(
            new CreateCourseCommand("C# Fundamentals", null, teacherId),
            CancellationToken.None);

        // Assert
        AssertFailedWithoutSaving(
            result,
            CreateCourseError.TeacherAssignmentNotAllowed);
    }

    [Fact]
    public async Task Handle_WhenAssignedTeacherIsInvalid_ShouldReturnInvalidTeacher()
    {
        // Arrange
        var handler = CreateHandler(
            new FakeCurrentUser(Guid.NewGuid(), true, ["Admin"]),
            isActiveTeacher: false);

        // Act
        var result = await handler.Handle(
            new CreateCourseCommand("C# Fundamentals", null, Guid.NewGuid()),
            CancellationToken.None);

        // Assert
        AssertFailedWithoutSaving(result, CreateCourseError.InvalidTeacher);
    }

    [Fact]
    public async Task Handle_WhenTeacherIsNoLongerActive_ShouldReturnInvalidTeacher()
    {
        // Arrange
        var handler = CreateHandler(
            new FakeCurrentUser(Guid.NewGuid(), true, ["Teacher"]),
            isActiveTeacher: false);

        // Act
        var result = await handler.Handle(
            new CreateCourseCommand("C# Fundamentals", null, null),
            CancellationToken.None);

        // Assert
        AssertFailedWithoutSaving(result, CreateCourseError.InvalidTeacher);
    }

    private CreateCourseCommandHandler CreateHandler(
        ICurrentUser currentUser,
        bool isActiveTeacher = true)
    {
        return new CreateCourseCommandHandler(
            currentUser,
            new FakeTeacherValidator(isActiveTeacher),
            _courseRepository.Object,
            _unitOfWork,
            new FixedTimeProvider(Now));
    }

    private void AssertFailedWithoutSaving(
        CreateCourseResult result,
        CreateCourseError expectedError)
    {
        Assert.False(result.Succeeded);
        Assert.Null(result.Course);
        Assert.Equal(expectedError, result.Error);

        _courseRepository.Verify(
            repository => repository.AddAsync(
                It.IsAny<Course>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        Assert.False(_unitOfWork.SaveChangesCalled);
    }

    private sealed class FakeCurrentUser(
        Guid? userId,
        bool isAuthenticated,
        IReadOnlyCollection<string> roles) : ICurrentUser
    {
        public Guid? UserId => userId;
        public bool IsAuthenticated => isAuthenticated;
        public IReadOnlyCollection<string> Roles => roles;

        public bool IsInRole(string role) =>
            roles.Contains(role, StringComparer.Ordinal);
    }

    private sealed class FakeTeacherValidator(bool isValid)
        : ITeacherValidator
    {
        public Task<bool> IsActiveTeacherAsync(
            Guid teacherId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(isValid);
        }
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public bool SaveChangesCalled { get; private set; }

        public Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default)
        {
            SaveChangesCalled = true;
            return Task.FromResult(1);
        }

        public Task<T> ExecuteInTransactionAsync<T>(
            Func<CancellationToken, Task<T>> work,
            CancellationToken cancellationToken = default) =>
            work(cancellationToken);

        public void DiscardChanges()
        {
        }
    }

    private sealed class FixedTimeProvider(DateTimeOffset now)
        : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}

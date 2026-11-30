
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.UseCases.Commands.CreateCourse;
using EducationPlatform.Domain.Entities;

namespace EducationPlatform.UnitTests.Application.Courses;

public class CreateCourseCommandHandlerTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Handle_WhenAdminCreatesCourse_ShouldUseSpecifiedTeacher()
    {
        // Arrange
        var adminId = Guid.NewGuid();
        var teacherId = Guid.NewGuid();

        var currentUser = new FakeCurrentUser(
            adminId, true, ["Admin"]);

        var courseRepository = new FakeCourseRepository();
        var unitOfWork = new FakeUnitOfWork();

        var handler = new CreateCourseCommandHandler(
            currentUser,
            new FakeTeacherValidator(true),
            courseRepository,
            unitOfWork,
            new FixedTimeProvider(Now));

        var command = new CreateCourseCommand(
            "Advanced C#",
            null,
            teacherId);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.Succeeded);
        Assert.NotNull(result.Course);
        Assert.Equal(teacherId, result.Course.TeacherId);
        Assert.True(unitOfWork.SaveChangesCalled);
    }

    [Fact]
    public async Task Handle_WhenStudentCreatesCourse_ShouldReturnFailure()
    {
        // Arrange
        var currentUser = new FakeCurrentUser(
            Guid.NewGuid(), true, ["Student"]);

        var courseRepository = new FakeCourseRepository();
        var unitOfWork = new FakeUnitOfWork();

        var handler = new CreateCourseCommandHandler(
            currentUser,
            new FakeTeacherValidator(true),
            courseRepository,
            unitOfWork,
            new FixedTimeProvider(Now));

        // Act
        var result = await handler.Handle(
            new CreateCourseCommand("C# Fundamentals", null, null),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(
            "You are not authorized to create courses.",
            result.Error);
        Assert.Null(courseRepository.AddedCourse);
        Assert.False(unitOfWork.SaveChangesCalled);
    }

    [Fact]
    public async Task Handle_WhenAssignedTeacherIsInvalid_ShouldReturnFailure()
    {
        // Arrange
        var teacherId = Guid.NewGuid();

        var currentUser = new FakeCurrentUser(
            Guid.NewGuid(), true, ["Admin"]);

        var courseRepository = new FakeCourseRepository();
        var unitOfWork = new FakeUnitOfWork();

        var handler = new CreateCourseCommandHandler(
            currentUser,
            new FakeTeacherValidator(false),
            courseRepository,
            unitOfWork,
            new FixedTimeProvider(Now));

        // Act
        var result = await handler.Handle(
            new CreateCourseCommand("C# Fundamentals", null, teacherId),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Null(courseRepository.AddedCourse);
        Assert.False(unitOfWork.SaveChangesCalled);
    }

    [Fact]
    public async Task Handle_WhenTeacherCreatesCourse_ShouldCreateCourseForCurrentUser()
    {
        // Arrange
        var teacherId = Guid.NewGuid();

        var currentUser = new FakeCurrentUser(
            teacherId,
            true,
            ["Teacher"]);

        var teacherValidator = new FakeTeacherValidator(true);
        var courseRepository = new FakeCourseRepository();
        var unitOfWork = new FakeUnitOfWork();

        var handler = new CreateCourseCommandHandler(
            currentUser,
            teacherValidator,
            courseRepository,
            unitOfWork,
            new FixedTimeProvider(Now));

        var command = new CreateCourseCommand(
            "C# Fundamentals",
            "Introduction to C#",
            null);

        // Act
        var result = await handler.Handle(
            command,
            CancellationToken.None);

        // Assert
        Assert.True(result.Succeeded);
        Assert.NotNull(result.Course);
        Assert.Equal("C# Fundamentals", result.Course.Title);
        Assert.Equal(teacherId, result.Course.TeacherId);
        Assert.Equal(Now, result.Course.CreatedAt);

        Assert.Same(result.Course, courseRepository.AddedCourse);
        Assert.True(unitOfWork.SaveChangesCalled);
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

    private sealed class FakeCourseRepository : ICourseRepository
    {
        public Course? AddedCourse { get; private set; }

        public Task AddAsync(
            Course course,
            CancellationToken cancellationToken = default)
        {
            AddedCourse = course;
            return Task.CompletedTask;
        }

        public Task<Course?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<Course?>(null);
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
    }

    private sealed class FixedTimeProvider(DateTimeOffset now)
        : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}

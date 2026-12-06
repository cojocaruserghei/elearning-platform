using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.Enrollments.UseCases.Commands.WithdrawEnrollment;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.Enrollments;

public sealed class WithdrawEnrollmentCommandHandlerTests
{
    private readonly Mock<ICurrentUser> _currentUser = new();
    private readonly Mock<ICourseRepository> _courseRepository = new();
    private readonly Mock<IEnrollmentRepository> _enrollmentRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<ICourseClassroomEvictor> _classroomEvictor = new();
    private readonly FixedTimeProvider _timeProvider;
    private readonly WithdrawEnrollmentCommandHandler _handler;

    private static readonly Guid CourseId =
        Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static readonly Guid StudentId =
        Guid.Parse("22222222-2222-2222-2222-222222222222");

    private static readonly DateTimeOffset Now =
        new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    public WithdrawEnrollmentCommandHandlerTests()
    {
        _timeProvider = new FixedTimeProvider(Now);

        SetupCourse(CourseStatus.Published);

        _handler = new WithdrawEnrollmentCommandHandler(
            _currentUser.Object,
            _courseRepository.Object,
            _enrollmentRepository.Object,
            _unitOfWork.Object,
            _timeProvider,
            _classroomEvictor.Object);
    }

    [Fact]
    public async Task Handle_Withdrawn_EvictsFromOpenClassroomsAfterTheSave()
    {
        // Arrange (017 research R6)
        var enrollment = Enrollment.Create(CourseId, StudentId, Now.AddDays(-5));
        var calls = new List<string>();
        SetupAuthenticatedStudent();
        SetupEnrollment(enrollment);
        _unitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("save"))
            .ReturnsAsync(1);
        _classroomEvictor
            .Setup(x => x.EvictStudentAsync(CourseId, StudentId, It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("evict"))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _handler.Handle(new WithdrawEnrollmentCommand(CourseId), CancellationToken.None);

        // Assert
        Assert.True(result.Succeeded);
        Assert.Equal(["save", "evict"], calls);
    }

    [Fact]
    public async Task Handle_AlreadyWithdrawn_EvictsNoOne()
    {
        // Arrange
        var enrollment = Enrollment.Create(CourseId, StudentId, Now.AddDays(-5));
        enrollment.Withdraw(Now.AddDays(-1));
        SetupAuthenticatedStudent();
        SetupEnrollment(enrollment);

        // Act
        var result = await _handler.Handle(new WithdrawEnrollmentCommand(CourseId), CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        _classroomEvictor.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_StudentWithActiveEnrollment_WithdrawsEnrollment()
    {
        // Arrange
        var enrollment = Enrollment.Create(CourseId, StudentId, Now.AddDays(-5));

        SetupAuthenticatedStudent();
        SetupEnrollment(enrollment);

        // Act
        var result = await _handler.Handle(
            new WithdrawEnrollmentCommand(CourseId),
            CancellationToken.None);

        // Assert
        Assert.True(result.Succeeded);
        Assert.Null(result.Error);
        Assert.Same(enrollment, result.Enrollment);
        Assert.Equal(EnrollmentStatus.Withdrawn, enrollment.Status);
        Assert.Equal(Now, enrollment.WithdrawnAt);

        _unitOfWork.Verify(
            unitOfWork => unitOfWork.SaveChangesAsync(
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData("Teacher")]
    [InlineData("Admin")]
    public async Task Handle_UserIsNotStudent_ReturnsForbidden(string role)
    {
        // Arrange
        SetupAuthenticatedUser(role);

        // Act
        var result = await _handler.Handle(
            new WithdrawEnrollmentCommand(CourseId),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(WithdrawEnrollmentError.Forbidden, result.Error);

        _enrollmentRepository.Verify(
            repository => repository.GetByCourseAndStudentAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        VerifySaveChanges(Times.Never());
    }

    [Fact]
    public async Task Handle_UserIsNotAuthenticated_ReturnsForbidden()
    {
        // Arrange
        _currentUser.Setup(user => user.IsAuthenticated).Returns(false);
        _currentUser.Setup(user => user.UserId).Returns(StudentId);
        _currentUser.Setup(user => user.IsInRole("Student")).Returns(true);

        // Act
        var result = await _handler.Handle(
            new WithdrawEnrollmentCommand(CourseId),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(WithdrawEnrollmentError.Forbidden, result.Error);

        VerifySaveChanges(Times.Never());
    }

    [Fact]
    public async Task Handle_AuthenticatedUserHasNoId_ReturnsForbidden()
    {
        // Arrange
        _currentUser.Setup(user => user.IsAuthenticated).Returns(true);
        _currentUser.Setup(user => user.UserId).Returns((Guid?)null);
        _currentUser.Setup(user => user.IsInRole("Student")).Returns(true);

        // Act
        var result = await _handler.Handle(
            new WithdrawEnrollmentCommand(CourseId),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(WithdrawEnrollmentError.Forbidden, result.Error);

        VerifySaveChanges(Times.Never());
    }

    [Fact]
    public async Task Handle_EnrollmentDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        SetupAuthenticatedStudent();

        _enrollmentRepository
            .Setup(repository => repository.GetByCourseAndStudentAsync(
                CourseId,
                StudentId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Enrollment?)null);

        // Act
        var result = await _handler.Handle(
            new WithdrawEnrollmentCommand(CourseId),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(WithdrawEnrollmentError.NotFound, result.Error);

        VerifySaveChanges(Times.Never());
    }

    [Fact]
    public async Task Handle_EnrollmentIsAlreadyWithdrawn_ReturnsAlreadyWithdrawn()
    {
        // Arrange
        var enrollment = Enrollment.Create(CourseId, StudentId, Now.AddDays(-5));
        enrollment.Withdraw(Now.AddDays(-2));

        SetupAuthenticatedStudent();
        SetupEnrollment(enrollment);

        // Act
        var result = await _handler.Handle(
            new WithdrawEnrollmentCommand(CourseId),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(
            WithdrawEnrollmentError.AlreadyWithdrawn,
            result.Error);

        Assert.Equal(Now.AddDays(-2), enrollment.WithdrawnAt);

        VerifySaveChanges(Times.Never());
    }

    [Fact]
    public async Task Handle_UsesCurrentUserIdToFindEnrollment()
    {
        // Arrange
        var enrollment = Enrollment.Create(CourseId, StudentId, Now.AddDays(-5));

        SetupAuthenticatedStudent();
        SetupEnrollment(enrollment);

        // Act
        await _handler.Handle(
            new WithdrawEnrollmentCommand(CourseId),
            CancellationToken.None);

        // Assert
        _enrollmentRepository.Verify(
            repository => repository.GetByCourseAndStudentAsync(
                CourseId,
                StudentId,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData(CourseStatus.Draft)]
    [InlineData(CourseStatus.Published)]
    public async Task Handle_CourseNotArchived_AllowsWithdrawal(CourseStatus status)
    {
        // Arrange
        var enrollment = Enrollment.Create(CourseId, StudentId, Now.AddDays(-5));

        SetupAuthenticatedStudent();
        SetupEnrollment(enrollment);
        SetupCourse(status);

        // Act
        var result = await _handler.Handle(
            new WithdrawEnrollmentCommand(CourseId),
            CancellationToken.None);

        // Assert
        Assert.True(result.Succeeded);
        Assert.Equal(EnrollmentStatus.Withdrawn, enrollment.Status);
    }

    [Fact]
    public async Task Handle_CourseIsArchived_ReturnsCourseArchivedAndKeepsEnrollmentActive()
    {
        // Arrange
        var enrollment = Enrollment.Create(CourseId, StudentId, Now.AddDays(-5));

        SetupAuthenticatedStudent();
        SetupEnrollment(enrollment);
        SetupCourse(CourseStatus.Archived);

        // Act
        var result = await _handler.Handle(
            new WithdrawEnrollmentCommand(CourseId),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(WithdrawEnrollmentError.CourseArchived, result.Error);
        Assert.Equal(EnrollmentStatus.Active, enrollment.Status);
        Assert.Null(enrollment.WithdrawnAt);

        VerifySaveChanges(Times.Never());
    }

    private void SetupCourse(CourseStatus status)
    {
        var course = Course.Create("Course", null, Guid.NewGuid(), Now.AddDays(-30));

        if (status == CourseStatus.Published)
        {
            course.Publish(Now.AddDays(-20));
        }
        else if (status == CourseStatus.Archived)
        {
            course.Archive(Now.AddDays(-1));
        }

        _courseRepository
            .Setup(repository => repository.GetByIdAsync(CourseId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);
    }

    private void SetupAuthenticatedStudent()
    {
        _currentUser.Setup(user => user.IsAuthenticated).Returns(true);
        _currentUser.Setup(user => user.UserId).Returns(StudentId);
        _currentUser.Setup(user => user.IsInRole("Student")).Returns(true);
    }

    private void SetupAuthenticatedUser(string role)
    {
        _currentUser.Setup(user => user.IsAuthenticated).Returns(true);
        _currentUser.Setup(user => user.UserId).Returns(StudentId);
        _currentUser.Setup(user => user.IsInRole(role)).Returns(true);
    }

    private void SetupEnrollment(Enrollment enrollment)
    {
        _enrollmentRepository
            .Setup(repository => repository.GetByCourseAndStudentAsync(
                CourseId,
                StudentId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(enrollment);
    }

    private void VerifySaveChanges(Times times)
    {
        _unitOfWork.Verify(
            unitOfWork => unitOfWork.SaveChangesAsync(
                It.IsAny<CancellationToken>()),
            times);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}

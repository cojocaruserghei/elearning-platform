using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.Enrollments.UseCases.Commands.WithdrawEnrollment;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.Enrollments;

public sealed class WithdrawEnrollmentCommandHandlerTests
{
    private readonly Mock<ICurrentUser> _currentUser = new();
    private readonly Mock<IEnrollmentRepository> _enrollmentRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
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

        _handler = new WithdrawEnrollmentCommandHandler(
            _currentUser.Object,
            _enrollmentRepository.Object,
            _unitOfWork.Object,
            _timeProvider);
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

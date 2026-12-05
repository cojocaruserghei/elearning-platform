using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.Enrollments.UseCases.Queries.GetMyCourseEnrollment;
using EducationPlatform.Domain.Entities;
using Moq;

namespace EducationPlatform.UnitTests.Application.Enrollments;

public sealed class GetMyCourseEnrollmentQueryHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    private readonly Guid studentId = Guid.NewGuid();
    private readonly Guid courseId = Guid.NewGuid();
    private readonly Mock<ICurrentUser> currentUser = new();
    private readonly Mock<IEnrollmentRepository> enrollmentRepository = new();

    [Fact]
    public async Task Handle_StudentWithEnrollment_ReturnsIt()
    {
        // Arrange
        AuthenticateAs("Student");
        var enrollment = Enrollment.Create(courseId, studentId, Now);
        enrollmentRepository
            .Setup(x => x.GetByCourseAndStudentAsync(courseId, studentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(enrollment);

        // Act
        var result = await CreateHandler().Handle(new GetMyCourseEnrollmentQuery(courseId), CancellationToken.None);

        // Assert
        Assert.True(result.Succeeded);
        Assert.Same(enrollment, result.Enrollment);
    }

    [Fact]
    public async Task Handle_StudentWithoutEnrollment_ReturnsNotFound()
    {
        // Arrange
        AuthenticateAs("Student");

        // Act
        var result = await CreateHandler().Handle(new GetMyCourseEnrollmentQuery(courseId), CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(GetMyCourseEnrollmentError.NotFound, result.Error);
    }

    [Theory]
    [InlineData("Teacher")]
    [InlineData("Admin")]
    public async Task Handle_NotStudent_ReturnsForbidden(string role)
    {
        // Arrange
        AuthenticateAs(role);

        // Act
        var result = await CreateHandler().Handle(new GetMyCourseEnrollmentQuery(courseId), CancellationToken.None);

        // Assert
        Assert.Equal(GetMyCourseEnrollmentError.Forbidden, result.Error);
        enrollmentRepository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_Unauthenticated_ReturnsForbidden()
    {
        // Arrange
        currentUser.SetupGet(x => x.IsAuthenticated).Returns(false);

        // Act
        var result = await CreateHandler().Handle(new GetMyCourseEnrollmentQuery(courseId), CancellationToken.None);

        // Assert
        Assert.Equal(GetMyCourseEnrollmentError.Forbidden, result.Error);
    }

    private GetMyCourseEnrollmentQueryHandler CreateHandler() =>
        new(currentUser.Object, enrollmentRepository.Object);

    private void AuthenticateAs(string role)
    {
        currentUser.SetupGet(x => x.IsAuthenticated).Returns(true);
        currentUser.SetupGet(x => x.UserId).Returns(studentId);
        currentUser.Setup(x => x.IsInRole(It.IsAny<string>())).Returns<string>(r => r == role);
    }
}

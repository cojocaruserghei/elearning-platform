using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Enrollments.DTO;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.Enrollments.UseCases.Queries.GetStudentEnrollments;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.Enrollments;

/// <summary>FR-009d: admins, and teachers linked to the student, list all of a student's enrollments.</summary>
public sealed class GetStudentEnrollmentsQueryHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    private readonly Guid studentId = Guid.NewGuid();
    private readonly Mock<ICurrentUser> currentUser = new();
    private readonly Mock<IEnrollmentRepository> enrollmentRepository = new();

    [Fact]
    public async Task Handle_Admin_ReturnsEveryEnrollmentOfTheStudent()
    {
        // Arrange
        AuthenticateAs(Guid.NewGuid(), "Admin");
        ArrangeEnrollments(1, 20, 21);

        // Act
        var result = await Handle(1, 20);

        // Assert
        Assert.True(result.Succeeded);
        Assert.Equal(21, result.TotalCount);
        Assert.Equal(2, result.TotalPages);
        Assert.Single(result.Items!);
        enrollmentRepository.Verify(
            x => x.IsStudentLinkedToTeacherAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_LinkedTeacher_ReturnsEnrollments()
    {
        // Arrange
        var teacherId = Guid.NewGuid();
        AuthenticateAs(teacherId, "Teacher");
        enrollmentRepository
            .Setup(x => x.IsStudentLinkedToTeacherAsync(studentId, teacherId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        ArrangeEnrollments(1, 20, 1);

        // Act
        var result = await Handle(1, 20);

        // Assert
        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task Handle_UnlinkedTeacher_ReturnsNotFound()
    {
        // Arrange
        AuthenticateAs(Guid.NewGuid(), "Teacher");

        // Act
        var result = await Handle(1, 20);

        // Assert
        Assert.Equal(GetStudentEnrollmentsError.NotFound, result.Error);
        VerifyEnrollmentsNotRead();
    }

    [Fact]
    public async Task Handle_Student_ReturnsNotFound()
    {
        // Arrange
        AuthenticateAs(studentId, "Student");

        // Act
        var result = await Handle(1, 20);

        // Assert
        Assert.Equal(GetStudentEnrollmentsError.NotFound, result.Error);
        VerifyEnrollmentsNotRead();
    }

    [Fact]
    public async Task Handle_Unauthenticated_ReturnsNotFound()
    {
        // Arrange
        currentUser.SetupGet(x => x.IsAuthenticated).Returns(false);

        // Act
        var result = await Handle(1, 20);

        // Assert
        Assert.Equal(GetStudentEnrollmentsError.NotFound, result.Error);
    }

    private Task<GetStudentEnrollmentsResult> Handle(int pageNumber, int pageSize) =>
        new GetStudentEnrollmentsQueryHandler(currentUser.Object, enrollmentRepository.Object)
            .Handle(new GetStudentEnrollmentsQuery(studentId, pageNumber, pageSize), CancellationToken.None);

    private void AuthenticateAs(Guid userId, string role)
    {
        currentUser.SetupGet(x => x.IsAuthenticated).Returns(true);
        currentUser.SetupGet(x => x.UserId).Returns(userId);
        currentUser.Setup(x => x.IsInRole(It.IsAny<string>())).Returns<string>(r => r == role);
    }

    private void ArrangeEnrollments(int pageNumber, int pageSize, int totalCount)
    {
        IReadOnlyList<EnrollmentWithCourse> items =
        [
            new(Enrollment.Create(Guid.NewGuid(), studentId, Now), "Course", null, CourseStatus.Published)
        ];

        enrollmentRepository
            .Setup(x => x.GetByStudentAsync(studentId, pageNumber, pageSize, It.IsAny<CancellationToken>()))
            .ReturnsAsync((items, totalCount));
    }

    private void VerifyEnrollmentsNotRead() =>
        enrollmentRepository.Verify(
            x => x.GetByStudentAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
}

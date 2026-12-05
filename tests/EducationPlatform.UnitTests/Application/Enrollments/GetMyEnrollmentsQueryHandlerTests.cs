using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Enrollments.DTO;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.Enrollments.UseCases.Queries.GetMyEnrollments;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.Enrollments;

public sealed class GetMyEnrollmentsQueryHandlerTests
{
    private readonly Mock<ICurrentUser> _currentUser = new();
    private readonly Mock<IEnrollmentRepository> _enrollmentRepository = new();

    private GetMyEnrollmentsQueryHandler CreateHandler()
    {
        return new GetMyEnrollmentsQueryHandler(
            _currentUser.Object,
            _enrollmentRepository.Object);
    }

    [Fact]
    public async Task Handle_StudentHasEnrollments_ReturnsPaginatedResults()
    {
        var studentId = Guid.NewGuid();

        var enrollments = new List<EnrollmentWithCourse>
        {
            CreateEnrollment(studentId, "Course 1"),
            CreateEnrollment(studentId, "Course 2"),
            CreateEnrollment(studentId, "Course 3")
        };

        _currentUser.Setup(x => x.IsAuthenticated).Returns(true);
        _currentUser.Setup(x => x.UserId).Returns(studentId);
        _currentUser.Setup(x => x.IsInRole("Student")).Returns(true);

        _enrollmentRepository
            .Setup(x => x.GetByStudentAsync(
                studentId,
                1,
                2,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(((IReadOnlyList<EnrollmentWithCourse>)enrollments.Take(2).ToList(), 3));

        var handler = CreateHandler();

        var result = await handler.Handle(
            new GetMyEnrollmentsQuery(1, 2),
            CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Null(result.Error);
        Assert.Equal(3, result.TotalCount);
        Assert.Equal(2, result.Items!.Count);
        Assert.Equal(2, result.TotalPages);
        Assert.Equal(1, result.PageNumber);
        Assert.Equal(2, result.PageSize);

        _enrollmentRepository.Verify(
            x => x.GetByStudentAsync(
                studentId,
                1,
                2,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_UserIsNotAuthenticated_ReturnsForbidden()
    {
        _currentUser.Setup(x => x.IsAuthenticated).Returns(false);

        var handler = CreateHandler();

        var result = await handler.Handle(
            new GetMyEnrollmentsQuery(),
            CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(GetMyEnrollmentsError.Forbidden, result.Error);
        Assert.Null(result.Items);

        _enrollmentRepository.Verify(
            x => x.GetByStudentAsync(
                It.IsAny<Guid>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_UserIsNotStudent_ReturnsForbidden()
    {
        _currentUser.Setup(x => x.IsAuthenticated).Returns(true);
        _currentUser.Setup(x => x.UserId).Returns(Guid.NewGuid());
        _currentUser.Setup(x => x.IsInRole("Student")).Returns(false);

        var handler = CreateHandler();

        var result = await handler.Handle(
            new GetMyEnrollmentsQuery(),
            CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(GetMyEnrollmentsError.Forbidden, result.Error);
        Assert.Null(result.Items);

        _enrollmentRepository.Verify(
            x => x.GetByStudentAsync(
                It.IsAny<Guid>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_UserIdIsNull_ReturnsForbidden()
    {
        _currentUser.Setup(x => x.IsAuthenticated).Returns(true);
        _currentUser.Setup(x => x.UserId).Returns((Guid?)null);

        var handler = CreateHandler();

        var result = await handler.Handle(
            new GetMyEnrollmentsQuery(),
            CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(GetMyEnrollmentsError.Forbidden, result.Error);
        Assert.Null(result.Items);

        _enrollmentRepository.Verify(
            x => x.GetByStudentAsync(
                It.IsAny<Guid>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_StudentHasNoEnrollments_ReturnsEmptyResult()
    {
        var studentId = Guid.NewGuid();

        _currentUser.Setup(x => x.IsAuthenticated).Returns(true);
        _currentUser.Setup(x => x.UserId).Returns(studentId);
        _currentUser.Setup(x => x.IsInRole("Student")).Returns(true);

        _enrollmentRepository
            .Setup(x => x.GetByStudentAsync(
                studentId,
                1,
                20,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(((IReadOnlyList<EnrollmentWithCourse>)
                Array.Empty<EnrollmentWithCourse>(), 0));

        var handler = CreateHandler();

        var result = await handler.Handle(
            new GetMyEnrollmentsQuery(),
            CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Empty(result.Items!);
        Assert.Equal(0, result.TotalCount);
        Assert.Equal(0, result.TotalPages);
    }

    [Theory]
    [InlineData(0, 20, 0)]
    [InlineData(20, 20, 1)]
    [InlineData(21, 20, 2)]
    [InlineData(21, 10, 3)]
    public void TotalPages_RoundsUp(int totalCount, int pageSize, int expectedTotalPages)
    {
        var result = GetMyEnrollmentsResult.Success([], totalCount, 1, pageSize);

        Assert.Equal(expectedTotalPages, result.TotalPages);
    }

    private static EnrollmentWithCourse CreateEnrollment(
        Guid studentId,
        string courseTitle)
    {
        var enrollment = Enrollment.Create(
            Guid.NewGuid(),
            studentId,
            DateTimeOffset.UtcNow);

        return new EnrollmentWithCourse(
            enrollment,
            courseTitle,
            $"Description for {courseTitle}",
            CourseStatus.Published);
    }
}

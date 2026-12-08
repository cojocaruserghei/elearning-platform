using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Enrollments.DTO;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.Enrollments.UseCases.Queries.GetTeacherStudents;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.Enrollments;

/// <summary>018 US4: a teacher's current and former students; emails only for admins (014 FR-005).</summary>
public sealed class GetTeacherStudentsQueryHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 10, 0, 0, TimeSpan.Zero);

    private readonly Guid teacherId = Guid.NewGuid();
    private readonly Mock<ICurrentUser> currentUser = new();
    private readonly Mock<IEnrollmentRepository> enrollmentRepository = new();
    private TeacherStudentFilter? passedFilter;
    private Guid? passedTeacherId;

    [Fact]
    public async Task Handle_Teacher_PassesTrimmedFilterAndReturnsItemsWithoutEmails()
    {
        AuthenticateAs(teacherId, "Teacher");
        var courseId = Guid.NewGuid();
        var courses = new[] { new TeacherCourseOption(courseId, "Algebra I", CourseStatus.Published) };
        ArrangePage([CreateStudent("Ana", "ana@example.com")], 41, courses);

        var result = await Handle(new GetTeacherStudentsQuery("  ana ", courseId, TeacherStudentStatusFilter.Left, 3, 20));

        Assert.True(result.Succeeded);
        Assert.Equal(teacherId, passedTeacherId);
        Assert.Equal(new TeacherStudentFilter("ana", courseId, TeacherStudentStatusFilter.Left, 3, 20, SearchEmail: false), passedFilter);
        var student = Assert.Single(result.Items!);
        Assert.Equal("Ana", student.DisplayName);
        Assert.Null(student.Email);
        Assert.Same(courses, result.Courses);
        Assert.Equal(41, result.TotalCount);
        Assert.Equal(3, result.Page);
        Assert.Equal(20, result.PageSize);
        Assert.Equal(3, result.TotalPages);
    }

    [Fact]
    public async Task Handle_AdminWhoTeaches_GetsEmailsAndSearchesThem()
    {
        AuthenticateAs(teacherId, "Teacher", "Admin");
        ArrangePage([CreateStudent("Ana", "ana@example.com")], 1, []);

        var result = await Handle(new GetTeacherStudentsQuery("ana@"));

        Assert.True(passedFilter!.SearchEmail);
        Assert.Equal("ana@example.com", Assert.Single(result.Items!).Email);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_BlankSearch_PassesNull(string? search)
    {
        AuthenticateAs(teacherId, "Teacher");
        ArrangePage([], 0, []);

        await Handle(new GetTeacherStudentsQuery(search));

        Assert.Null(passedFilter!.Search);
    }

    [Theory]
    [InlineData("Student")]
    [InlineData("Admin")]
    public async Task Handle_WithoutTeacherRole_ReturnsForbidden(string role)
    {
        AuthenticateAs(teacherId, role);

        var result = await Handle(new GetTeacherStudentsQuery());

        Assert.False(result.Succeeded);
        Assert.Equal(GetTeacherStudentsError.Forbidden, result.Error);
        VerifyNoRepositoryCall();
    }

    [Fact]
    public async Task Handle_NotSignedIn_ReturnsForbidden()
    {
        currentUser.SetupGet(x => x.IsAuthenticated).Returns(false);

        var result = await Handle(new GetTeacherStudentsQuery());

        Assert.Equal(GetTeacherStudentsError.Forbidden, result.Error);
        VerifyNoRepositoryCall();
    }

    private Task<GetTeacherStudentsResult> Handle(GetTeacherStudentsQuery query) =>
        new GetTeacherStudentsQueryHandler(currentUser.Object, enrollmentRepository.Object)
            .Handle(query, CancellationToken.None);

    private void AuthenticateAs(Guid userId, params string[] roles)
    {
        currentUser.SetupGet(x => x.IsAuthenticated).Returns(true);
        currentUser.SetupGet(x => x.UserId).Returns(userId);
        currentUser.Setup(x => x.IsInRole(It.IsAny<string>())).Returns<string>(roles.Contains);
    }

    private void ArrangePage(
        IReadOnlyList<TeacherStudent> items,
        int totalCount,
        IReadOnlyList<TeacherCourseOption> courses)
    {
        enrollmentRepository
            .Setup(x => x.GetTeacherStudentsPageAsync(It.IsAny<Guid>(), It.IsAny<TeacherStudentFilter>(), It.IsAny<CancellationToken>()))
            .Callback<Guid, TeacherStudentFilter, CancellationToken>((id, filter, _) =>
            {
                passedTeacherId = id;
                passedFilter = filter;
            })
            .ReturnsAsync((items, totalCount, courses));
    }

    private void VerifyNoRepositoryCall() =>
        enrollmentRepository.Verify(
            x => x.GetTeacherStudentsPageAsync(It.IsAny<Guid>(), It.IsAny<TeacherStudentFilter>(), It.IsAny<CancellationToken>()),
            Times.Never);

    private static TeacherStudent CreateStudent(string name, string email) =>
        new(
            Guid.NewGuid(),
            name,
            email,
            null,
            true,
            Now.AddDays(-30),
            [new TeacherStudentCourse(Guid.NewGuid(), "Algebra I", CourseStatus.Published, EnrollmentStatus.Active, Now.AddDays(-30), null, false)]);
}

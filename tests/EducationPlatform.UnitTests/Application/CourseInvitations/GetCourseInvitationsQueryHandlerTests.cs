using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseInvitations;
using EducationPlatform.Application.CourseInvitations.Interfaces;
using EducationPlatform.Application.CourseInvitations.UseCases.Queries.GetCourseInvitations;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.CourseInvitations;

public sealed class GetCourseInvitationsQueryHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);

    private readonly Guid teacherId = Guid.NewGuid();
    private readonly Guid studentId = Guid.NewGuid();
    private readonly Course course;
    private readonly Mock<ICourseRepository> courses = new();
    private readonly Mock<ICourseSessionRepository> sessions = new();
    private readonly Mock<ICourseInvitationRepository> invitations = new();
    private readonly Mock<IUserProfileRepository> profiles = new();

    private bool started;

    public GetCourseInvitationsQueryHandlerTests()
    {
        course = Course.Create("Algebra", null, teacherId, Now.AddDays(-10));
        course.Publish(Now.AddDays(-9));
        courses.Setup(x => x.GetByIdAsync(course.Id, It.IsAny<CancellationToken>())).ReturnsAsync(course);
        sessions.Setup(x => x.HasStartedSessionAsync(course.Id, It.IsAny<CancellationToken>())).ReturnsAsync(() => started);
        profiles.Setup(x => x.GetDisplayNamesAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, string> { [teacherId] = "Ion", [studentId] = "Ana" });
        invitations
            .Setup(x => x.ListByCourseAsync(course.Id, It.IsAny<IReadOnlyCollection<InvitationStatus>?>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(([], 0));
    }

    [Theory]
    [InlineData("Admin")]
    [InlineData("Student")]
    public async Task Handle_NonTeacher_IsForbidden(string role)
    {
        var result = await Handler(new TestUser(teacherId, role)).Handle(Query(null), CancellationToken.None);

        Assert.Equal(GetCourseInvitationsError.Forbidden, result.Error);
    }

    [Fact]
    public async Task Handle_AnotherTeacher_IsForbidden()
    {
        var result = await Handler(new TestUser(Guid.NewGuid(), "Teacher")).Handle(Query(null), CancellationToken.None);

        Assert.Equal(GetCourseInvitationsError.Forbidden, result.Error);
    }

    [Fact]
    public async Task Handle_UnknownCourse_IsNotFound()
    {
        var result = await Owner().Handle(new GetCourseInvitationsQuery(Guid.NewGuid(), null, 1, 20), CancellationToken.None);

        Assert.Equal(GetCourseInvitationsError.NotFound, result.Error);
    }

    [Fact]
    public async Task Handle_MapsRows_WithShownStatusAndNamesFromOneLookup()
    {
        started = true;
        var byStudent = CourseInvitation.CreateForStudent(course.Id, teacherId, studentId, Hash(), Now.AddHours(-1));
        var byEmail = CourseInvitation.CreateForEmail(course.Id, teacherId, "bob@example.com", Hash(), Now.AddHours(-2));
        byEmail.Decline(Now.AddMinutes(-30));
        invitations
            .Setup(x => x.ListByCourseAsync(course.Id, null, 2, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(([byStudent, byEmail], 12));

        var result = await Owner().Handle(new GetCourseInvitationsQuery(course.Id, null, 2, 10), CancellationToken.None);

        Assert.Equal(
            [
                new CourseInvitationListItem(byStudent.Id, "student", "Ana", null, InvitationStatus.Expired, Now.AddHours(-1), null, "Ion"),
                new CourseInvitationListItem(byEmail.Id, "email", null, "bob@example.com", InvitationStatus.Declined, Now.AddHours(-2), Now.AddMinutes(-30), "Ion")
            ],
            result.Items);
        Assert.Equal(12, result.TotalCount);
        Assert.Equal(2, result.TotalPages);
        profiles.Verify(
            x => x.GetDisplayNamesAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_StatusFilter_IsMappedToStoredStatuses()
    {
        started = true;

        await Owner().Handle(Query(InvitationStatus.Expired), CancellationToken.None);

        invitations.Verify(x => x.ListByCourseAsync(
            course.Id,
            It.Is<IReadOnlyCollection<InvitationStatus>?>(s =>
                s != null && s.Count == 2 && s.Contains(InvitationStatus.Expired) && s.Contains(InvitationStatus.Pending)),
            1,
            20,
            It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task Handle_PendingFilter_AfterStart_AsksForNothing()
    {
        started = true;

        await Owner().Handle(Query(InvitationStatus.Pending), CancellationToken.None);

        invitations.Verify(x => x.ListByCourseAsync(
            course.Id,
            It.Is<IReadOnlyCollection<InvitationStatus>?>(s => s != null && s.Count == 0),
            1,
            20,
            It.IsAny<CancellationToken>()));
    }

    private GetCourseInvitationsQuery Query(InvitationStatus? status) => new(course.Id, status, 1, 20);

    private GetCourseInvitationsQueryHandler Owner() => Handler(new TestUser(teacherId, "Teacher"));

    private GetCourseInvitationsQueryHandler Handler(TestUser user) =>
        new(user, courses.Object, sessions.Object, invitations.Object, profiles.Object);

    private static string Hash() => InvitationTokens.Create().Hash;
}

public sealed class GetCourseInvitationsQueryValidatorTests
{
    private readonly GetCourseInvitationsQueryValidator validator = new();

    [Theory]
    [InlineData(1, 1, true)]
    [InlineData(100, 100, true)]
    [InlineData(0, 20, false)]
    [InlineData(1, 0, false)]
    [InlineData(1, 101, false)]
    public void Validate_PageAndPageSize(int page, int pageSize, bool valid)
    {
        Assert.Equal(valid, validator.Validate(new GetCourseInvitationsQuery(Guid.NewGuid(), null, page, pageSize)).IsValid);
    }

    [Fact]
    public void Validate_RejectsUnknownStatusAndEmptyCourse()
    {
        Assert.False(validator.Validate(new GetCourseInvitationsQuery(Guid.NewGuid(), (InvitationStatus)99, 1, 20)).IsValid);
        Assert.False(validator.Validate(new GetCourseInvitationsQuery(Guid.Empty, null, 1, 20)).IsValid);
    }
}

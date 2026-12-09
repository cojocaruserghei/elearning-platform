using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseInvitations;
using EducationPlatform.Application.CourseInvitations.DTO;
using EducationPlatform.Application.CourseInvitations.Interfaces;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.Enrollments.UseCases.Commands.EnrollStudent;
using EducationPlatform.Application.Identity.DTO;
using EducationPlatform.Application.Identity.Interfaces;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.UnitTests.Application.CourseInvitations;
using Moq;

namespace EducationPlatform.UnitTests.Application.Enrollments;

/// <summary>Spec 008 research R3: enrolling with an invitation, by token or found by ID or email.</summary>
public sealed class EnrollStudentWithInvitationTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);

    private readonly Guid studentId = Guid.NewGuid();
    private readonly Guid teacherId = Guid.NewGuid();
    private readonly Course course;

    private readonly Mock<ICourseRepository> courses = new();
    private readonly Mock<IEnrollmentRepository> enrollments = new();
    private readonly Mock<ICourseInvitationRepository> invitations = new();
    private readonly Mock<ICourseSessionRepository> sessions = new();
    private readonly Mock<IIdentityService> identity = new();
    private readonly Mock<IEnrollmentNotifier> notifier = new();
    private readonly Mock<IUnitOfWork> unitOfWork = new();
    private readonly List<Enrollment> added = [];

    private Enrollment? existing;
    private bool started;

    public EnrollStudentWithInvitationTests()
    {
        course = Course.Create("Algebra", null, teacherId, Now.AddDays(-10));
        course.Publish(Now.AddDays(-9));

        courses.Setup(x => x.GetByIdAsync(course.Id, It.IsAny<CancellationToken>())).ReturnsAsync(course);
        enrollments.Setup(x => x.GetByCourseAndStudentAsync(course.Id, studentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => existing);
        enrollments.Setup(x => x.AddAsync(It.IsAny<Enrollment>(), It.IsAny<CancellationToken>()))
            .Callback<Enrollment, CancellationToken>((enrollment, _) => added.Add(enrollment))
            .Returns(Task.CompletedTask);
        sessions.Setup(x => x.HasStartedSessionAsync(course.Id, It.IsAny<CancellationToken>())).ReturnsAsync(() => started);
        identity.Setup(x => x.FindByIdAsync(studentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserAccount(studentId, "Ana@Example.com", "ana", "Ana", false, true, null, ["Student"]));
    }

    [Fact]
    public async Task Token_ForMe_EnrollsAndAcceptsInOneSave()
    {
        var (token, invitation) = WithToken(CourseInvitation.CreateForStudent(course.Id, teacherId, studentId, Hash(), Now.AddDays(-1)));

        var result = await Enroll(token);

        Assert.True(result.Succeeded);
        Assert.Single(added);
        Assert.Equal(InvitationStatus.Accepted, invitation.Status);
        Assert.Equal(Now, invitation.RespondedAt);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Token_Accepted_TellsTheTeacherItWasAnInvitation()
    {
        var (token, _) = WithToken(CourseInvitation.CreateForStudent(course.Id, teacherId, studentId, Hash(), Now.AddDays(-1)));

        Assert.True((await Enroll(token)).Succeeded);

        notifier.Verify(x => x.StudentEnrolledAsync(course, "Ana", true, It.IsAny<CancellationToken>()), Times.Once);
        notifier.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task NoInvitation_TellsTheTeacherItWasAPlainEnrollment()
    {
        Assert.True((await Enroll(null)).Succeeded);

        notifier.Verify(x => x.StudentEnrolledAsync(course, "Ana", false, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task InvalidInvitation_NotifiesNobody()
    {
        Assert.False((await Enroll("not-a-token")).Succeeded);

        notifier.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Token_ForMyEmail_IgnoringCase_Enrolls()
    {
        var (token, invitation) = WithToken(CourseInvitation.CreateForEmail(course.Id, teacherId, "ana@example.com", Hash(), Now.AddDays(-1)));

        var result = await Enroll(token);

        Assert.True(result.Succeeded);
        Assert.Equal(InvitationStatus.Accepted, invitation.Status);
    }

    [Fact]
    public async Task Token_ForAnotherEmail_IsForAnotherUser()
    {
        var (token, invitation) = WithToken(CourseInvitation.CreateForEmail(course.Id, teacherId, "bob@example.com", Hash(), Now.AddDays(-1)));

        var result = await Enroll(token);

        Assert.Equal(EnrollStudentError.InvitationForAnotherUser, result.Error);
        Assert.Equal(InvitationStatus.Pending, invitation.Status);
        AssertNotSaved();
    }

    [Fact]
    public async Task Token_ForAnotherStudent_IsForAnotherUser()
    {
        var (token, _) = WithToken(CourseInvitation.CreateForStudent(course.Id, teacherId, Guid.NewGuid(), Hash(), Now.AddDays(-1)));

        Assert.Equal(EnrollStudentError.InvitationForAnotherUser, (await Enroll(token)).Error);
        AssertNotSaved();
    }

    [Theory]
    [InlineData("short")]
    [InlineData("not a token at all, with spaces and too long to be one")]
    public async Task Token_Malformed_IsNotValid_WithoutALookup(string token)
    {
        Assert.Equal(EnrollStudentError.InvitationNotValid, (await Enroll(token)).Error);
        invitations.Verify(x => x.GetByTokenHashAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        AssertNotSaved();
    }

    [Fact]
    public async Task Token_Unknown_IsNotValid()
    {
        Assert.Equal(EnrollStudentError.InvitationNotValid, (await Enroll(InvitationTokens.Create().Token)).Error);
        AssertNotSaved();
    }

    [Fact]
    public async Task Token_OfAnotherCourse_IsNotValid()
    {
        var (token, _) = WithToken(CourseInvitation.CreateForStudent(Guid.NewGuid(), teacherId, studentId, Hash(), Now.AddDays(-1)));

        Assert.Equal(EnrollStudentError.InvitationNotValid, (await Enroll(token)).Error);
        AssertNotSaved();
    }

    [Fact]
    public async Task Token_NotPending_IsNotValid()
    {
        var invitation = CourseInvitation.CreateForStudent(course.Id, teacherId, studentId, Hash(), Now.AddDays(-1));
        invitation.Revoke(Now.AddHours(-1));
        var (token, _) = WithToken(invitation);

        Assert.Equal(EnrollStudentError.InvitationNotValid, (await Enroll(token)).Error);
        AssertNotSaved();
    }

    [Fact]
    public async Task Token_AfterTheCourseStarted_IsNotValid()
    {
        var (token, invitation) = WithToken(
            CourseInvitation.CreateForStudent(course.Id, teacherId, studentId, Hash(), Now.AddDays(-1)),
            courseStarted: true);

        Assert.Equal(EnrollStudentError.InvitationNotValid, (await Enroll(token)).Error);
        Assert.Equal(InvitationStatus.Pending, invitation.Status);
        AssertNotSaved();
    }

    [Fact]
    public async Task Token_LiftsARemovalBlock()
    {
        existing = Blocked();
        var (token, invitation) = WithToken(CourseInvitation.CreateForStudent(course.Id, teacherId, studentId, Hash(), Now.AddDays(-1)));

        var result = await Enroll(token);

        Assert.True(result.Succeeded);
        Assert.False(existing.IsBlocked);
        Assert.Equal(EnrollmentStatus.Active, existing.Status);
        Assert.Equal(InvitationStatus.Accepted, invitation.Status);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task NoToken_UsesMyPendingInvitation_AndLiftsTheBlock()
    {
        existing = Blocked();
        var invitation = CourseInvitation.CreateForEmail(course.Id, teacherId, "ana@example.com", Hash(), Now.AddDays(-1));
        invitations.Setup(x => x.FindPendingForUserAsync(course.Id, studentId, "ana@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(invitation);

        var result = await Enroll(null);

        Assert.True(result.Succeeded);
        Assert.False(existing.IsBlocked);
        Assert.Equal(InvitationStatus.Accepted, invitation.Status);
    }

    [Fact]
    public async Task NoToken_PendingInvitationAfterStart_IsIgnored_AndTheBlockStays()
    {
        existing = Blocked();
        started = true;
        var invitation = CourseInvitation.CreateForStudent(course.Id, teacherId, studentId, Hash(), Now.AddDays(-1));
        invitations.Setup(x => x.FindPendingForUserAsync(course.Id, studentId, "ana@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(invitation);

        var result = await Enroll(null);

        Assert.Equal(EnrollStudentError.RemovedByStaff, result.Error);
        Assert.Equal(InvitationStatus.Pending, invitation.Status);
        AssertNotSaved();
    }

    [Fact]
    public async Task NoToken_NoInvitation_FollowsThe002Rules()
    {
        var result = await Enroll(null);

        Assert.True(result.Succeeded);
        Assert.Single(added);

        existing = Blocked();
        added.Clear();
        unitOfWork.Invocations.Clear();

        Assert.Equal(EnrollStudentError.RemovedByStaff, (await Enroll(null)).Error);
        AssertNotSaved();
    }

    // Spec 008 Edge Cases: an invited address that belongs to a Teacher or Admin can't enroll (002).
    [Theory]
    [InlineData("Teacher")]
    [InlineData("Admin")]
    public async Task Token_UsedByANonStudent_IsForbidden(string role)
    {
        var (token, invitation) = WithToken(CourseInvitation.CreateForEmail(course.Id, teacherId, "ana@example.com", Hash(), Now.AddDays(-1)));

        var result = await Handler(new TestUser(studentId, role)).Handle(new EnrollStudentCommand(course.Id, token), CancellationToken.None);

        Assert.Equal(EnrollStudentError.Forbidden, result.Error);
        Assert.Equal(InvitationStatus.Pending, invitation.Status);
    }

    private (string Token, CourseInvitation Invitation) WithToken(CourseInvitation template, bool courseStarted = false)
    {
        var (token, hash) = InvitationTokens.Create();
        var invitation = template.StudentId is { } id
            ? CourseInvitation.CreateForStudent(template.CourseId, template.InvitedByTeacherId, id, hash, template.CreatedAt)
            : CourseInvitation.CreateForEmail(template.CourseId, template.InvitedByTeacherId, template.Email!, hash, template.CreatedAt);

        if (template.Status == InvitationStatus.Revoked)
        {
            invitation.Revoke(template.RespondedAt!.Value);
        }

        invitations.Setup(x => x.GetByTokenHashAsync(hash, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new InvitationWithCourse(invitation, course.Title, course.Status, courseStarted));

        return (token, invitation);
    }

    private Enrollment Blocked()
    {
        var enrollment = Enrollment.Create(course.Id, studentId, Now.AddDays(-5));
        enrollment.RemoveByStaff(teacherId, Now.AddDays(-2));
        return enrollment;
    }

    private Task<EnrollStudentResult> Enroll(string? token) =>
        Handler(new TestUser(studentId, "Student")).Handle(new EnrollStudentCommand(course.Id, token), CancellationToken.None);

    private EnrollStudentCommandHandler Handler(ICurrentUser user) =>
        new(
            user,
            courses.Object,
            enrollments.Object,
            invitations.Object,
            sessions.Object,
            identity.Object,
            notifier.Object,
            unitOfWork.Object,
            new TestClock(Now));

    private static string Hash() => InvitationTokens.Create().Hash;

    private void AssertNotSaved()
    {
        Assert.Empty(added);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}

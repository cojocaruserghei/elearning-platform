using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseInvitations;
using EducationPlatform.Application.CourseInvitations.DTO;
using EducationPlatform.Application.CourseInvitations.Interfaces;
using EducationPlatform.Application.CourseInvitations.UseCases.Commands.RevokeCourseInvitation;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.CourseInvitations;

public sealed class RevokeCourseInvitationCommandHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);

    private readonly Guid teacherId = Guid.NewGuid();
    private readonly Course course;
    private readonly Mock<ICourseRepository> courses = new();
    private readonly Mock<ICourseInvitationRepository> invitations = new();
    private readonly Mock<IUnitOfWork> unitOfWork = new();

    public RevokeCourseInvitationCommandHandlerTests()
    {
        course = Course.Create("Algebra", null, teacherId, Now.AddDays(-10));
        course.Publish(Now.AddDays(-9));
        courses.Setup(x => x.GetByIdAsync(course.Id, It.IsAny<CancellationToken>())).ReturnsAsync(course);
    }

    [Theory]
    [InlineData("Admin")]
    [InlineData("Student")]
    public async Task Handle_NonTeacher_IsForbidden(string role)
    {
        var result = await Handler(new TestUser(teacherId, role)).Handle(new RevokeCourseInvitationCommand(course.Id, Guid.NewGuid()), CancellationToken.None);

        Assert.Equal(RevokeCourseInvitationError.Forbidden, result.Error);
    }

    [Fact]
    public async Task Handle_AnotherTeacher_IsForbidden()
    {
        var invitation = Stored(course.Id);

        var result = await Handler(new TestUser(Guid.NewGuid(), "Teacher")).Handle(new RevokeCourseInvitationCommand(course.Id, invitation.Id), CancellationToken.None);

        Assert.Equal(RevokeCourseInvitationError.Forbidden, result.Error);
        Assert.Equal(InvitationStatus.Pending, invitation.Status);
    }

    [Fact]
    public async Task Handle_UnknownCourse_OrInvitation_OrAnotherCourses_IsNotFound()
    {
        var elsewhere = Stored(Guid.NewGuid());

        Assert.Equal(RevokeCourseInvitationError.NotFound, (await Revoke(Guid.NewGuid(), Guid.NewGuid())).Error);
        Assert.Equal(RevokeCourseInvitationError.NotFound, (await Revoke(course.Id, Guid.NewGuid())).Error);
        Assert.Equal(RevokeCourseInvitationError.NotFound, (await Revoke(course.Id, elsewhere.Id)).Error);
        Assert.Equal(InvitationStatus.Pending, elsewhere.Status);
        AssertNotSaved();
    }

    [Fact]
    public async Task Handle_NotPending_IsNotPending()
    {
        var invitation = Stored(course.Id);
        invitation.Decline(Now.AddHours(-1));

        Assert.Equal(RevokeCourseInvitationError.NotPending, (await Revoke(course.Id, invitation.Id)).Error);
        AssertNotSaved();
    }

    [Fact]
    public async Task Handle_Pending_IsRevokedInOneSave()
    {
        var invitation = Stored(course.Id);

        var result = await Revoke(course.Id, invitation.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(InvitationStatus.Revoked, invitation.Status);
        Assert.Equal(Now, invitation.RespondedAt);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    private CourseInvitation Stored(Guid courseId)
    {
        var invitation = CourseInvitation.CreateForEmail(courseId, teacherId, "ana@example.com", InvitationTokens.Create().Hash, Now.AddDays(-1));
        invitations.Setup(x => x.GetByIdAsync(invitation.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new InvitationWithCourse(invitation, "Algebra", CourseStatus.Published, false));
        return invitation;
    }

    private Task<RevokeCourseInvitationResult> Revoke(Guid courseId, Guid invitationId) =>
        Handler(new TestUser(teacherId, "Teacher")).Handle(new RevokeCourseInvitationCommand(courseId, invitationId), CancellationToken.None);

    private RevokeCourseInvitationCommandHandler Handler(TestUser user) =>
        new(user, courses.Object, invitations.Object, unitOfWork.Object, new TestClock(Now));

    private void AssertNotSaved() =>
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
}

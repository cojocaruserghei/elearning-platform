using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseInvitations;
using EducationPlatform.Application.CourseInvitations.DTO;
using EducationPlatform.Application.CourseInvitations.Interfaces;
using EducationPlatform.Application.CourseInvitations.UseCases.Commands.DeclineInvitation;
using EducationPlatform.Application.Identity.DTO;
using EducationPlatform.Application.Identity.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.CourseInvitations;

public sealed class DeclineInvitationCommandHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);

    private readonly Guid studentId = Guid.NewGuid();
    private readonly Mock<IIdentityService> identity = new();
    private readonly Mock<ICourseInvitationRepository> invitations = new();
    private readonly Mock<IUnitOfWork> unitOfWork = new();

    public DeclineInvitationCommandHandlerTests()
    {
        identity.Setup(x => x.FindByIdAsync(studentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserAccount(studentId, "ana@example.com", "ana", "Ana", true, true, null, ["Student"]));
    }

    [Theory]
    [InlineData("Teacher")]
    [InlineData("Admin")]
    public async Task Handle_NonStudent_IsForbidden(string role)
    {
        var result = await Handler(new TestUser(studentId, role)).Handle(new DeclineInvitationCommand(Guid.NewGuid()), CancellationToken.None);

        Assert.Equal(DeclineInvitationError.Forbidden, result.Error);
    }

    [Fact]
    public async Task Handle_Unknown_IsNotFound()
    {
        Assert.Equal(DeclineInvitationError.NotFound, (await Decline(Guid.NewGuid())).Error);
        AssertNotSaved();
    }

    [Fact]
    public async Task Handle_SomeoneElses_IsNotFound()
    {
        var invitation = Stored(CourseInvitation.CreateForEmail(Guid.NewGuid(), Guid.NewGuid(), "bob@example.com", Hash(), Now));

        Assert.Equal(DeclineInvitationError.NotFound, (await Decline(invitation.Id)).Error);
        Assert.Equal(InvitationStatus.Pending, invitation.Status);
        AssertNotSaved();
    }

    [Fact]
    public async Task Handle_NotPending_IsNotPending()
    {
        var invitation = CourseInvitation.CreateForStudent(Guid.NewGuid(), Guid.NewGuid(), studentId, Hash(), Now);
        invitation.Revoke(Now);
        Stored(invitation);

        Assert.Equal(DeclineInvitationError.NotPending, (await Decline(invitation.Id)).Error);
        AssertNotSaved();
    }

    [Theory]
    [InlineData(CourseStatus.Draft, false)]
    [InlineData(CourseStatus.Published, true)]
    public async Task Handle_PendingButNotUsable_IsNoLongerValid(CourseStatus status, bool started)
    {
        var invitation = Stored(CourseInvitation.CreateForStudent(Guid.NewGuid(), Guid.NewGuid(), studentId, Hash(), Now), status, started);

        Assert.Equal(DeclineInvitationError.NoLongerValid, (await Decline(invitation.Id)).Error);
        Assert.Equal(InvitationStatus.Pending, invitation.Status);
        AssertNotSaved();
    }

    [Fact]
    public async Task Handle_MyEmailInvitation_IsDeclinedInOneSave()
    {
        var invitation = Stored(CourseInvitation.CreateForEmail(Guid.NewGuid(), Guid.NewGuid(), "ana@example.com", Hash(), Now.AddDays(-1)));

        var result = await Decline(invitation.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(InvitationStatus.Declined, invitation.Status);
        Assert.Equal(Now, invitation.RespondedAt);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    private CourseInvitation Stored(CourseInvitation invitation, CourseStatus status = CourseStatus.Published, bool started = false)
    {
        invitations.Setup(x => x.GetByIdAsync(invitation.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new InvitationWithCourse(invitation, "Algebra", status, started));
        return invitation;
    }

    private Task<DeclineInvitationResult> Decline(Guid invitationId) =>
        Handler(new TestUser(studentId, "Student")).Handle(new DeclineInvitationCommand(invitationId), CancellationToken.None);

    private DeclineInvitationCommandHandler Handler(TestUser user) =>
        new(user, identity.Object, invitations.Object, unitOfWork.Object, new TestClock(Now));

    private static string Hash() => InvitationTokens.Create().Hash;

    private void AssertNotSaved() =>
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
}

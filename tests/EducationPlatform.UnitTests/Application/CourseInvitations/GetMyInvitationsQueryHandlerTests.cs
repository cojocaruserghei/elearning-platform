using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseInvitations;
using EducationPlatform.Application.CourseInvitations.DTO;
using EducationPlatform.Application.CourseInvitations.Interfaces;
using EducationPlatform.Application.CourseInvitations.UseCases.Queries.GetMyInvitations;
using EducationPlatform.Application.Identity.DTO;
using EducationPlatform.Application.Identity.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.CourseInvitations;

public sealed class GetMyInvitationsQueryHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);

    private readonly Guid studentId = Guid.NewGuid();
    private readonly Guid teacherA = Guid.NewGuid();
    private readonly Guid teacherB = Guid.NewGuid();
    private readonly Mock<IIdentityService> identity = new();
    private readonly Mock<ICourseInvitationRepository> invitations = new();
    private readonly Mock<IUserProfileRepository> profiles = new();

    public GetMyInvitationsQueryHandlerTests()
    {
        identity.Setup(x => x.FindByIdAsync(studentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserAccount(studentId, "Ana@Example.com", "ana", "Ana", true, true, null, ["Student"]));
        profiles.Setup(x => x.GetDisplayNamesAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, string> { [teacherA] = "Ion", [teacherB] = "Maria" });
        invitations
            .Setup(x => x.ListPendingForUserAsync(It.IsAny<Guid>(), It.IsAny<string?>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
    }

    [Theory]
    [InlineData("Teacher")]
    [InlineData("Admin")]
    public async Task Handle_NonStudent_GetsAnEmptyList(string role)
    {
        var result = await Handler(new TestUser(studentId, role)).Handle(new GetMyInvitationsQuery(), CancellationToken.None);

        Assert.Empty(result.Items);
        invitations.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_Anonymous_GetsAnEmptyList()
    {
        var result = await Handler(TestUser.Anonymous).Handle(new GetMyInvitationsQuery(), CancellationToken.None);

        Assert.Empty(result.Items);
    }

    [Fact]
    public async Task Handle_MatchesByIdOrNormalizedEmail_KeepsUsableOnes_InOrder()
    {
        var byId = Item(CourseInvitation.CreateForStudent(Guid.NewGuid(), teacherA, studentId, Hash(), Now.AddHours(-1)), "Algebra");
        var byEmail = Item(CourseInvitation.CreateForEmail(Guid.NewGuid(), teacherB, "ana@example.com", Hash(), Now.AddHours(-2)), "Physics");
        var started = Item(CourseInvitation.CreateForStudent(Guid.NewGuid(), teacherA, studentId, Hash(), Now.AddHours(-3)), "Started", started: true);
        var unpublished = Item(CourseInvitation.CreateForStudent(Guid.NewGuid(), teacherA, studentId, Hash(), Now.AddHours(-4)), "Draft", CourseStatus.Draft);
        invitations
            .Setup(x => x.ListPendingForUserAsync(studentId, "ana@example.com", InvitationRules.MaxMyInvitations, It.IsAny<CancellationToken>()))
            .ReturnsAsync([byId, byEmail, started, unpublished]);

        var result = await Handler(new TestUser(studentId, "Student")).Handle(new GetMyInvitationsQuery(), CancellationToken.None);

        Assert.Equal(
            [
                new MyInvitation(byId.Invitation.Id, byId.Invitation.CourseId, "Algebra", "Ion", Now.AddHours(-1)),
                new MyInvitation(byEmail.Invitation.Id, byEmail.Invitation.CourseId, "Physics", "Maria", Now.AddHours(-2))
            ],
            result.Items);
        profiles.Verify(
            x => x.GetDisplayNamesAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_AsksForAtMostFifty()
    {
        await Handler(new TestUser(studentId, "Student")).Handle(new GetMyInvitationsQuery(), CancellationToken.None);

        Assert.Equal(50, InvitationRules.MaxMyInvitations);
        invitations.Verify(
            x => x.ListPendingForUserAsync(studentId, "ana@example.com", 50, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static InvitationWithCourse Item(
        CourseInvitation invitation,
        string title,
        CourseStatus status = CourseStatus.Published,
        bool started = false) =>
        new(invitation, title, status, started);

    private static string Hash() => InvitationTokens.Create().Hash;

    private GetMyInvitationsQueryHandler Handler(TestUser user) =>
        new(user, identity.Object, invitations.Object, profiles.Object);
}

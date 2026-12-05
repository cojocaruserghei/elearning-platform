using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseInvitations;
using EducationPlatform.Application.CourseInvitations.DTO;
using EducationPlatform.Application.CourseInvitations.Interfaces;
using EducationPlatform.Application.CourseInvitations.UseCases.Queries.GetInvitationPreview;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.CourseInvitations;

public sealed class GetInvitationPreviewQueryHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);

    private readonly Guid courseId = Guid.NewGuid();
    private readonly Guid teacherId = Guid.NewGuid();
    private readonly Mock<ICourseInvitationRepository> invitations = new();
    private readonly Mock<IUserProfileRepository> profiles = new();

    public GetInvitationPreviewQueryHandlerTests()
    {
        profiles.Setup(x => x.GetDisplayNameAsync(teacherId, It.IsAny<CancellationToken>())).ReturnsAsync("Ion Teacher");
    }

    [Theory]
    [InlineData("")]
    [InlineData("short")]
    [InlineData("has spaces and is not a token at all, not even close")]
    public async Task Handle_MalformedToken_IsNotFound_WithoutALookup(string token)
    {
        var result = await Handler().Handle(new GetInvitationPreviewQuery(token), CancellationToken.None);

        Assert.Equal(GetInvitationPreviewError.NotFound, result.Error);
        invitations.Verify(x => x.GetByTokenHashAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_UnknownToken_IsNotFound()
    {
        var result = await Handler().Handle(new GetInvitationPreviewQuery(InvitationTokens.Create().Token), CancellationToken.None);

        Assert.Equal(GetInvitationPreviewError.NotFound, result.Error);
    }

    [Fact]
    public async Task Handle_EmailInvitation_ReturnsTheCourseAndTeacherOnly()
    {
        var token = Stored(
            CourseInvitation.CreateForEmail(courseId, teacherId, "ana@example.com", Placeholder(), Now),
            CourseStatus.Published,
            started: false);

        var result = await Handler().Handle(new GetInvitationPreviewQuery(token), CancellationToken.None);

        Assert.Equal(new InvitationPreview(courseId, "Algebra", "Ion Teacher", true, InvitationKinds.Email), result.Preview);
    }

    [Theory]
    [InlineData(CourseStatus.Published, true, false)]
    [InlineData(CourseStatus.Draft, false, false)]
    [InlineData(CourseStatus.Archived, false, false)]
    [InlineData(CourseStatus.Published, false, true)]
    public async Task Handle_IsUsable_FollowsInvitationValidity(CourseStatus status, bool started, bool usable)
    {
        var token = Stored(
            CourseInvitation.CreateForStudent(courseId, teacherId, Guid.NewGuid(), Placeholder(), Now),
            status,
            started);

        var result = await Handler().Handle(new GetInvitationPreviewQuery(token), CancellationToken.None);

        Assert.Equal(usable, result.Preview!.IsUsable);
        Assert.Equal(InvitationKinds.Student, result.Preview.Kind);
    }

    [Fact]
    public async Task Handle_DeclinedInvitation_IsNotUsable()
    {
        var invitation = CourseInvitation.CreateForStudent(courseId, teacherId, Guid.NewGuid(), Placeholder(), Now);
        invitation.Decline(Now.AddHours(1));
        var token = Stored(invitation, CourseStatus.Published, started: false);

        var result = await Handler().Handle(new GetInvitationPreviewQuery(token), CancellationToken.None);

        Assert.False(result.Preview!.IsUsable);
    }

    // Stores the invitation under a fresh token's hash and returns the token.
    private string Stored(CourseInvitation invitation, CourseStatus courseStatus, bool started)
    {
        var (token, hash) = InvitationTokens.Create();
        invitations.Setup(x => x.GetByTokenHashAsync(hash, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new InvitationWithCourse(invitation, "Algebra", courseStatus, started));
        return token;
    }

    private static string Placeholder() => InvitationTokens.Create().Hash;

    private GetInvitationPreviewQueryHandler Handler() => new(invitations.Object, profiles.Object);
}

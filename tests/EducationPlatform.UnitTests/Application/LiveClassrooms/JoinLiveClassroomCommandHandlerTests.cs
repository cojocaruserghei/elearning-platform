using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Access;
using EducationPlatform.Application.LiveClassrooms.DTO;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Application.LiveClassrooms.UseCases.Commands.JoinLiveClassroom;
using Moq;

namespace EducationPlatform.UnitTests.Application.LiveClassrooms;

public sealed class JoinLiveClassroomCommandHandlerTests
{
    private readonly ClassroomAccessFixture fixture = new();
    private readonly Mock<IClassroomBlockStore> blocks = new();
    private readonly Mock<IClassroomMediaGrantStore> mediaGrants = new();
    private readonly Mock<IUserProfileRepository> userProfiles = new();
    private readonly Mock<IClassroomConnectionTokenProvider> tokens = new();
    private readonly ClassroomConnectionToken token = new("wss://livekit.test", "jwt", ClassroomAccessFixture.Now.AddHours(1));

    public JoinLiveClassroomCommandHandlerTests()
    {
        userProfiles
            .Setup(r => r.GetDisplayNameAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(" Sam Student ");
        tokens
            .Setup(p => p.GenerateAsync(
                It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(token);
    }

    [Fact]
    public async Task Handle_Student_GetsATokenWithoutPublishRights()
    {
        var join = await JoinAsync();

        Assert.Same(token, join.Connection);
        Assert.Equal(fixture.StudentId, join.ParticipantId);
        Assert.Equal("Sam Student", join.DisplayName);
        Assert.False(join.IsModerator);
        Assert.False(join.CanPublishMedia);
        tokens.Verify(p => p.GenerateAsync(
            fixture.Classroom.Id, fixture.StudentId, "Sam Student", false, false, It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task Handle_StudentWithAMediaGrant_KeepsTheGrantOnRejoin()
    {
        // 004 FR-011b.
        mediaGrants
            .Setup(s => s.IsGrantedAsync(fixture.Classroom.Id, fixture.StudentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var join = await JoinAsync();

        Assert.True(join.CanPublishMedia);
        tokens.Verify(p => p.GenerateAsync(
            fixture.Classroom.Id, fixture.StudentId, "Sam Student", false, true, It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task Handle_Moderator_MayPublishAndIsNeverBlocked()
    {
        fixture.AllowAsTeacher();
        blocks.Setup(s => s.IsBlockedAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var join = await JoinAsync();

        Assert.True(join.IsModerator);
        Assert.True(join.CanPublishMedia);
    }

    [Fact]
    public async Task Handle_NoDisplayName_JoinsUnderTheGenericName()
    {
        // 004 FR-004a.
        userProfiles
            .Setup(r => r.GetDisplayNameAsync(fixture.StudentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        var join = await JoinAsync();

        Assert.Equal($"Participant {fixture.StudentId.ToString("N")[..4]}", join.DisplayName);
    }

    [Fact]
    public async Task Handle_RemovedStudent_IsRefused()
    {
        // 004 FR-011a.
        blocks
            .Setup(s => s.IsBlockedAsync(fixture.Classroom.Id, fixture.StudentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await AssertFailsWith(JoinLiveClassroomError.ParticipantRemoved);
    }

    [Fact]
    public async Task Handle_ClosedClassroom_IsRefused()
    {
        fixture.Classroom.Close(ClassroomAccessFixture.Now);

        await AssertFailsWith(JoinLiveClassroomError.ClassroomClosed);
    }

    [Theory]
    [InlineData(ClassroomAccessError.Forbidden, JoinLiveClassroomError.Forbidden)]
    [InlineData(ClassroomAccessError.NotFound, JoinLiveClassroomError.NotFound)]
    public async Task Handle_AccessRefused_MapsTheError(ClassroomAccessError accessError, JoinLiveClassroomError error)
    {
        fixture.Refuse(accessError);

        await AssertFailsWith(error);
    }

    private async Task<ClassroomJoin> JoinAsync()
    {
        var result = await CreateHandler().Handle(new JoinLiveClassroomCommand(fixture.Classroom.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Null(result.Error);
        return result.Join!;
    }

    private async Task AssertFailsWith(JoinLiveClassroomError error)
    {
        var result = await CreateHandler().Handle(new JoinLiveClassroomCommand(fixture.Classroom.Id), CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(error, result.Error);
        Assert.Null(result.Join);
        tokens.VerifyNoOtherCalls();
    }

    private JoinLiveClassroomCommandHandler CreateHandler() =>
        new(fixture.Service.Object, blocks.Object, mediaGrants.Object, userProfiles.Object, tokens.Object);
}

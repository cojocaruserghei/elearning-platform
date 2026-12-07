using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.Identity;
using EducationPlatform.Application.Identity.DTO;
using EducationPlatform.Application.Identity.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Access;
using EducationPlatform.Application.LiveClassrooms.DTO;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Application.LiveClassrooms.UseCases.Commands.AllowClassroomParticipant;
using EducationPlatform.Application.LiveClassrooms.UseCases.Commands.RemoveClassroomParticipant;
using EducationPlatform.Application.LiveClassrooms.UseCases.Commands.SetParticipantMediaPermission;
using EducationPlatform.Domain.Entities;
using Moq;

namespace EducationPlatform.UnitTests.Application.LiveClassrooms;

public sealed class ClassroomModerationCommandHandlerTests
{
    private readonly ClassroomAccessFixture fixture = new();
    private readonly Mock<IClassroomPresenceStore> presence = new();
    private readonly Mock<IClassroomBlockStore> blocks = new();
    private readonly Mock<IClassroomMediaGrantStore> mediaGrants = new();
    private readonly Mock<IClassroomHandRaiseStore> hands = new();
    private readonly Mock<ILiveKitRoomService> liveKit = new();
    private readonly Mock<IEnrollmentRepository> enrollments = new();
    private readonly Mock<IIdentityService> identity = new();

    public ClassroomModerationCommandHandlerTests()
    {
        fixture.AllowAsTeacher();
        presence
            .Setup(s => s.GetParticipantsAsync(fixture.Classroom.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new ClassroomParticipant(fixture.StudentId, "Sam")]);
        enrollments
            .Setup(r => r.GetByCourseAndStudentAsync(fixture.Course.Id, fixture.StudentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Enrollment.Create(fixture.Course.Id, fixture.StudentId, ClassroomAccessFixture.Now.AddDays(-3)));
    }

    [Fact]
    public async Task Remove_Moderator_BlocksFirstThenRemovesFromLiveKit()
    {
        var calls = new List<string>();
        blocks.Setup(s => s.BlockAsync(fixture.Classroom.Id, fixture.StudentId, It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("block")).Returns(Task.CompletedTask);
        liveKit.Setup(s => s.RemoveParticipantAsync(fixture.Classroom.Id, fixture.StudentId, It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("livekit")).Returns(Task.CompletedTask);
        hands.Setup(s => s.LowerHandAsync(fixture.Classroom.Id, fixture.StudentId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        mediaGrants.Setup(s => s.RevokeAsync(fixture.Classroom.Id, fixture.StudentId, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await Remove(fixture.StudentId);

        Assert.True(result.Succeeded);
        Assert.True(result.HandWasLowered);
        Assert.True(result.MediaGrantWasRevoked);
        Assert.Equal(["block", "livekit"], calls);
    }

    [Fact]
    public async Task Remove_Student_IsForbidden()
    {
        fixture.AllowAsStudent();

        await AssertRemoveFailsWith(RemoveClassroomParticipantError.Forbidden, Guid.NewGuid());
    }

    [Fact]
    public async Task Remove_TheCoursesTeacher_IsRefused()
    {
        await AssertRemoveFailsWith(RemoveClassroomParticipantError.CannotRemoveModerator, fixture.TeacherId);
    }

    [Fact]
    public async Task Remove_AnAdminWhoJoined_IsRefused()
    {
        var adminId = Guid.NewGuid();
        presence
            .Setup(s => s.GetParticipantsAsync(fixture.Classroom.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new ClassroomParticipant(fixture.StudentId, "Sam"), new ClassroomParticipant(adminId, "Ada")]);
        identity
            .Setup(s => s.FindByIdAsync(adminId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserAccount(
                adminId, "ada@example.test", "ada@example.test", "Ada", true, true, null, [IdentityRules.AdminRole]));

        await AssertRemoveFailsWith(RemoveClassroomParticipantError.CannotRemoveModerator, adminId);
    }

    [Fact]
    public async Task Remove_ParticipantNotConnected_IsRefused()
    {
        await AssertRemoveFailsWith(RemoveClassroomParticipantError.ParticipantNotFound, Guid.NewGuid());
    }

    [Fact]
    public async Task Remove_ClosedClassroom_IsRefused()
    {
        fixture.Classroom.Close(ClassroomAccessFixture.Now);

        await AssertRemoveFailsWith(RemoveClassroomParticipantError.ClassroomClosed, fixture.StudentId);
    }

    [Fact]
    public async Task Remove_MissingClassroom_IsNotFound()
    {
        fixture.Refuse(ClassroomAccessError.NotFound);

        await AssertRemoveFailsWith(RemoveClassroomParticipantError.NotFound, fixture.StudentId);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Allow_Moderator_LiftsTheBlock(bool wasBlocked)
    {
        blocks.Setup(s => s.UnblockAsync(fixture.Classroom.Id, fixture.StudentId, It.IsAny<CancellationToken>())).ReturnsAsync(wasBlocked);

        var result = await AllowHandler().Handle(
            new AllowClassroomParticipantCommand(fixture.Classroom.Id, fixture.StudentId),
            CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(wasBlocked, result.WasBlocked);
    }

    [Fact]
    public async Task Allow_Student_IsForbidden()
    {
        fixture.AllowAsStudent();

        var result = await AllowHandler().Handle(
            new AllowClassroomParticipantCommand(fixture.Classroom.Id, Guid.NewGuid()),
            CancellationToken.None);

        Assert.Equal(AllowClassroomParticipantError.Forbidden, result.Error);
        blocks.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SetMedia_Moderator_StoresTheGrantAndUpdatesLiveKit(bool allow)
    {
        mediaGrants
            .Setup(s => s.GetGrantedAsync(fixture.Classroom.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(allow ? [fixture.StudentId] : []);

        var result = await SetMedia(fixture.StudentId, allow);

        Assert.True(result.Succeeded);
        Assert.Equal(allow ? [fixture.StudentId] : [], result.GrantedParticipantIds);
        mediaGrants.Verify(s => s.GrantAsync(fixture.Classroom.Id, fixture.StudentId, It.IsAny<CancellationToken>()), allow ? Times.Once() : Times.Never());
        mediaGrants.Verify(s => s.RevokeAsync(fixture.Classroom.Id, fixture.StudentId, It.IsAny<CancellationToken>()), allow ? Times.Never() : Times.Once());
        liveKit.Verify(s => s.UpdateMediaPermissionAsync(fixture.Classroom.Id, fixture.StudentId, allow, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SetMedia_StudentNotInTheLiveKitRoom_StillKeepsTheGrant()
    {
        liveKit
            .Setup(s => s.UpdateMediaPermissionAsync(fixture.Classroom.Id, fixture.StudentId, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var result = await SetMedia(fixture.StudentId, allow: true);

        Assert.True(result.Succeeded);
        mediaGrants.Verify(s => s.GrantAsync(fixture.Classroom.Id, fixture.StudentId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SetMedia_TheCoursesTeacher_IsRefused()
    {
        await AssertSetMediaFailsWith(SetParticipantMediaPermissionError.ParticipantNotStudent, fixture.TeacherId);
    }

    [Fact]
    public async Task SetMedia_UserNotActivelyEnrolled_IsRefused()
    {
        await AssertSetMediaFailsWith(SetParticipantMediaPermissionError.ParticipantNotStudent, Guid.NewGuid());
    }

    [Fact]
    public async Task SetMedia_Student_IsForbidden()
    {
        fixture.AllowAsStudent();

        await AssertSetMediaFailsWith(SetParticipantMediaPermissionError.Forbidden, fixture.StudentId);
    }

    [Fact]
    public async Task SetMedia_ClosedClassroom_IsRefused()
    {
        fixture.Classroom.Close(ClassroomAccessFixture.Now);

        await AssertSetMediaFailsWith(SetParticipantMediaPermissionError.ClassroomClosed, fixture.StudentId);
    }

    private Task<RemoveClassroomParticipantResult> Remove(Guid participantId) =>
        new RemoveClassroomParticipantCommandHandler(
                fixture.Service.Object, presence.Object, blocks.Object, mediaGrants.Object, hands.Object, liveKit.Object, identity.Object)
            .Handle(new RemoveClassroomParticipantCommand(fixture.Classroom.Id, participantId), CancellationToken.None);

    private async Task AssertRemoveFailsWith(RemoveClassroomParticipantError error, Guid participantId)
    {
        var result = await Remove(participantId);

        Assert.False(result.Succeeded);
        Assert.Equal(error, result.Error);
        blocks.Verify(s => s.BlockAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        liveKit.VerifyNoOtherCalls();
    }

    private AllowClassroomParticipantCommandHandler AllowHandler() => new(fixture.Service.Object, blocks.Object);

    private Task<SetParticipantMediaPermissionResult> SetMedia(Guid participantId, bool allow) =>
        new SetParticipantMediaPermissionCommandHandler(fixture.Service.Object, enrollments.Object, mediaGrants.Object, liveKit.Object)
            .Handle(new SetParticipantMediaPermissionCommand(fixture.Classroom.Id, participantId, allow), CancellationToken.None);

    private async Task AssertSetMediaFailsWith(SetParticipantMediaPermissionError error, Guid participantId)
    {
        var result = await SetMedia(participantId, allow: true);

        Assert.False(result.Succeeded);
        Assert.Equal(error, result.Error);
        mediaGrants.VerifyNoOtherCalls();
        liveKit.VerifyNoOtherCalls();
    }
}

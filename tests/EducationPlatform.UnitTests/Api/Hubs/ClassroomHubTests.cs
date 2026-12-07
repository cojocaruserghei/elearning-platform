using EducationPlatform.Api.Hubs;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.LiveClassrooms.DTO;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Application.LiveClassrooms.UseCases.Commands.AllowClassroomParticipant;
using EducationPlatform.Application.LiveClassrooms.UseCases.Commands.RemoveClassroomParticipant;
using EducationPlatform.Application.LiveClassrooms.UseCases.Commands.SendClassroomMessage;
using EducationPlatform.Application.LiveClassrooms.UseCases.Commands.SetParticipantMediaPermission;
using EducationPlatform.Application.LiveClassrooms.UseCases.Commands.ShareClassroomMaterial;
using EducationPlatform.Application.LiveClassrooms.UseCases.Queries.GetClassroomMessages;
using EducationPlatform.Application.LiveClassrooms.UseCases.Queries.GetLiveClassroom;
using EducationPlatform.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.SignalR;
using Moq;

namespace EducationPlatform.UnitTests.Api.Hubs;

/// <summary>
/// SignalR creates a new hub instance for every call, so each test step builds a new hub on the same
/// connection context (004 Gap 1 and 2).
/// </summary>
public sealed class ClassroomHubTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    private readonly Guid teacherId = Guid.NewGuid();
    private readonly Guid studentId = Guid.NewGuid();
    private readonly LiveClassroom classroom = LiveClassroom.Create(Guid.NewGuid(), Now.AddMinutes(-10));
    private readonly Mock<ISender> sender = new();
    private readonly Mock<ICurrentUser> currentUser = new();
    private readonly Mock<IUserProfileRepository> userProfiles = new();
    private readonly InMemoryPresenceStore presence = new();
    private readonly InMemoryHandRaiseStore hands = new();
    private readonly Mock<IClassroomBlockStore> blocks = new();
    private readonly Mock<IClassroomMediaGrantStore> mediaGrants = new();
    private readonly Mock<IClassroomEvictionChannel> evictions = new();
    private readonly ClassroomConnectionRegistry registry = new();
    private readonly CourseSession session = CourseSession.Create(Guid.NewGuid(), "Lesson 1", null, Now, Now.AddHours(1), Now.AddDays(-1));
    private GetLiveClassroomResult? classroomQueryOverride;
    private readonly Mock<TimeProvider> timeProvider = new();
    private readonly RecordingHubClients clients = new();
    private readonly RecordingGroupManager groups = new();

    public ClassroomHubTests()
    {
        timeProvider.Setup(provider => provider.GetUtcNow()).Returns(Now);
        userProfiles
            .Setup(repository => repository.GetDisplayNameAsync(studentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync("Sam Student");
        userProfiles
            .Setup(repository => repository.GetDisplayNameAsync(teacherId, It.IsAny<CancellationToken>()))
            .ReturnsAsync("Tina Teacher");
        // The access check makes the course's teacher a moderator.
        sender
            .Setup(s => s.Send(It.IsAny<GetLiveClassroomQuery>(), It.IsAny<CancellationToken>()))
            .Returns(() => Task.FromResult(
                classroomQueryOverride ??
                GetLiveClassroomResult.Success(classroom, session, "Algebra", isModerator: currentUser.Object.UserId == teacherId)));
        mediaGrants
            .Setup(store => store.GetGrantedAsync(classroom.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        evictions
            .Setup(channel => channel.PublishAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Callback<Guid, Guid, CancellationToken>((classroomId, participantId, _) => registry.Abort(classroomId, participantId))
            .Returns(Task.CompletedTask);
        sender
            .Setup(s => s.Send(It.IsAny<GetClassroomMessagesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetClassroomMessagesResult.Success([]));
    }

    private string GroupName => ClassroomHub.GetGroupName(classroom.Id);

    [Fact]
    public async Task OnConnectedAsync_AllowedUser_JoinsGroupAndReceivesTheClassroomState()
    {
        var context = await ConnectAsync(studentId, "Student");

        Assert.False(context.Aborted);
        Assert.Contains((context.ConnectionId, GroupName), groups.Memberships);
        Assert.Contains(presence.Participants(classroom.Id), p => p.UserId == studentId && p.DisplayName == "Sam Student");
        Assert.Single(clients.To("caller", "ParticipantsUpdated"));
        Assert.Single(clients.To("caller", "RaisedHandsUpdated"));
        Assert.Single(clients.To("caller", "ChatHistoryReceived"));
        Assert.Single(clients.To($"others-in-group:{GroupName}", "ParticipantJoined"));
    }

    [Fact]
    public async Task OnConnectedAsync_SecondConnectionOfTheSameUser_DoesNotAnnounceTheUserAgain()
    {
        await ConnectAsync(studentId, "Student");
        await ConnectAsync(studentId, "Student");

        Assert.Single(clients.Named("ParticipantJoined"));
    }

    [Fact]
    public async Task OnConnectedAsync_ClassroomNotAllowed_AbortsTheConnection()
    {
        ClassroomQueryReturns(GetLiveClassroomResult.Failure(GetLiveClassroomError.Forbidden));

        var context = await ConnectAsync(studentId, "Student");

        Assert.True(context.Aborted);
        Assert.Empty(groups.Memberships);
        Assert.Empty(presence.Participants(classroom.Id));
    }

    [Fact]
    public async Task OnConnectedAsync_ClassroomClosed_AbortsTheConnection()
    {
        classroom.Close(Now);

        var context = await ConnectAsync(studentId, "Student");

        Assert.True(context.Aborted);
        Assert.Empty(presence.Participants(classroom.Id));
    }

    [Fact]
    public async Task OnConnectedAsync_NoClassroomInTheRoute_AbortsTheConnection()
    {
        var context = new FakeHubCallerContext(studentId, "Student", routeClassroomId: null);

        await NewHub(context, studentId).OnConnectedAsync();

        Assert.True(context.Aborted);
    }

    [Fact]
    public async Task SendMessage_AfterConnecting_BroadcastsTheMessageToTheGroup()
    {
        var context = await ConnectAsync(studentId, "Student");
        var message = new ClassroomChatMessage(Guid.NewGuid(), studentId, "Sam Student", "Hello", Now);
        sender
            .Setup(s => s.Send(
                It.Is<SendClassroomMessageCommand>(command => command.ClassroomId == classroom.Id && command.Content == "Hello"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(SendClassroomMessageResult.Success(message));

        await NewHub(context, studentId).SendMessage("Hello");

        var sent = Assert.Single(clients.To($"group:{GroupName}", "MessageReceived"));
        Assert.Same(message, sent.Arguments[0]);
    }

    // 017 contracts/classroom-hub.md ShareMaterial.
    [Fact]
    public async Task ShareMaterial_Succeeds_BroadcastsTheMessageToTheGroup()
    {
        var context = await ConnectAsync(teacherId, "Teacher");
        var materialId = Guid.NewGuid();
        var message = new ClassroomChatMessage(
            Guid.NewGuid(),
            teacherId,
            "Tina Teacher",
            "Slides",
            Now,
            new SharedMaterialCard(materialId, "slides.pdf", "application/pdf", 1024, "Clean"));
        sender
            .Setup(s => s.Send(
                It.Is<ShareClassroomMaterialCommand>(command =>
                    command.ClassroomId == classroom.Id && command.MaterialId == materialId && command.Content == "Slides"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(ShareClassroomMaterialResult.Success(message));

        await NewHub(context, teacherId).ShareMaterial(materialId, "Slides");

        var sent = Assert.Single(clients.To($"group:{GroupName}", "MessageReceived"));
        Assert.Same(message, sent.Arguments[0]);
    }

    [Theory]
    [InlineData(ShareClassroomMaterialError.Forbidden, "Only the course's teacher can share documents.")]
    [InlineData(ShareClassroomMaterialError.ClassroomClosed, "The classroom is closed.")]
    [InlineData(ShareClassroomMaterialError.MaterialNotFound, "The document was not found.")]
    [InlineData(ShareClassroomMaterialError.MaterialInOtherCourse, "The document belongs to another course.")]
    [InlineData(ShareClassroomMaterialError.MaterialRejected, "The document was rejected.")]
    [InlineData(ShareClassroomMaterialError.MaterialNotReady, "The document is still being checked. Share it when it's ready.")]
    [InlineData(ShareClassroomMaterialError.MessageTooLong, "The message is too long.")]
    public async Task ShareMaterial_Refused_ThrowsTheContractMessage(ShareClassroomMaterialError error, string expected)
    {
        var context = await ConnectAsync(teacherId, "Teacher");
        sender
            .Setup(s => s.Send(It.IsAny<ShareClassroomMaterialCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ShareClassroomMaterialResult.Failure(error));

        var exception = await Assert.ThrowsAsync<HubException>(() => NewHub(context, teacherId).ShareMaterial(Guid.NewGuid(), null));

        Assert.Equal(expected, exception.Message);
        Assert.Empty(clients.To($"group:{GroupName}", "MessageReceived"));
    }

    [Fact]
    public async Task SendMessage_WithoutConnecting_Throws()
    {
        var context = new FakeHubCallerContext(studentId, "Student", classroom.Id);

        await Assert.ThrowsAsync<HubException>(() => NewHub(context, studentId).SendMessage("Hello"));
    }

    [Fact]
    public async Task RaiseHand_AfterConnecting_QueuesTheHandUnderTheDisplayNameAndBroadcasts()
    {
        var context = await ConnectAsync(studentId, "Student");

        await NewHub(context, studentId).RaiseHand();

        var hand = Assert.Single(hands.Hands(classroom.Id));
        Assert.Equal(studentId, hand.UserId);
        Assert.Equal("Sam Student", hand.DisplayName);
        Assert.Equal(Now, hand.RaisedAt);
        Assert.Single(clients.To($"group:{GroupName}", "RaisedHandsUpdated"));
    }

    [Fact]
    public async Task LowerHand_AfterRaising_RemovesTheHandAndBroadcasts()
    {
        var context = await ConnectAsync(studentId, "Student");
        await NewHub(context, studentId).RaiseHand();

        await NewHub(context, studentId).LowerHand();

        Assert.Empty(hands.Hands(classroom.Id));
        Assert.Equal(2, clients.To($"group:{GroupName}", "RaisedHandsUpdated").Count());
    }

    [Fact]
    public async Task LowerParticipantHand_Moderator_LowersTheStudentsHand()
    {
        var student = await ConnectAsync(studentId, "Student");
        await NewHub(student, studentId).RaiseHand();
        var teacher = await ConnectAsync(teacherId, "Teacher");

        await NewHub(teacher, teacherId).LowerParticipantHand(studentId);

        Assert.Empty(hands.Hands(classroom.Id));
    }

    [Fact]
    public async Task LowerParticipantHand_NoLongerModerator_ThrowsAndKeepsTheHand()
    {
        var student = await ConnectAsync(studentId, "Student");
        await NewHub(student, studentId).RaiseHand();
        var teacher = await ConnectAsync(teacherId, "Teacher");
        classroomQueryOverride = GetLiveClassroomResult.Success(classroom, session, "Algebra", isModerator: false);

        await Assert.ThrowsAsync<HubException>(() => NewHub(teacher, teacherId).LowerParticipantHand(studentId));

        Assert.Single(hands.Hands(classroom.Id));
    }

    [Fact]
    public async Task LowerParticipantHand_Student_Throws()
    {
        var student = await ConnectAsync(studentId, "Student");

        await Assert.ThrowsAsync<HubException>(() => NewHub(student, studentId).LowerParticipantHand(teacherId));
    }

    [Fact]
    public async Task RemoveParticipant_Moderator_NotifiesTheParticipantAndClosesTheirConnections()
    {
        var student = await ConnectAsync(studentId, "Student");
        var teacher = await ConnectAsync(teacherId, "Teacher");
        sender
            .Setup(s => s.Send(new RemoveClassroomParticipantCommand(classroom.Id, studentId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(RemoveClassroomParticipantResult.Success(handWasLowered: true, mediaGrantWasRevoked: true));

        await NewHub(teacher, teacherId).RemoveParticipant(studentId);

        Assert.Single(clients.To($"user:{studentId}", "ParticipantRemoved"));
        evictions.Verify(channel => channel.PublishAsync(classroom.Id, studentId, It.IsAny<CancellationToken>()), Times.Once);
        Assert.True(student.Aborted);
        Assert.False(teacher.Aborted);
        Assert.Single(clients.To($"group:{GroupName}", "RaisedHandsUpdated"));
        Assert.Single(clients.To($"group:{GroupName}", "MediaPermissionsUpdated"));
    }

    [Fact]
    public async Task RemoveParticipant_CommandRefused_ThrowsAndClosesNothing()
    {
        var student = await ConnectAsync(studentId, "Student");
        var teacher = await ConnectAsync(teacherId, "Teacher");
        sender
            .Setup(s => s.Send(It.IsAny<RemoveClassroomParticipantCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(RemoveClassroomParticipantResult.Failure(RemoveClassroomParticipantError.ParticipantNotFound));

        await Assert.ThrowsAsync<HubException>(() => NewHub(teacher, teacherId).RemoveParticipant(studentId));

        Assert.False(student.Aborted);
        evictions.Verify(
            channel => channel.PublishAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task RemoveParticipant_Student_ThrowsWithoutSendingTheCommand()
    {
        await ConnectAsync(teacherId, "Teacher");
        var student = await ConnectAsync(studentId, "Student");

        await Assert.ThrowsAsync<HubException>(() => NewHub(student, studentId).RemoveParticipant(teacherId));
        sender.Verify(s => s.Send(It.IsAny<RemoveClassroomParticipantCommand>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task OnConnectedAsync_RemovedStudent_AbortsTheConnection()
    {
        blocks.Setup(store => store.IsBlockedAsync(classroom.Id, studentId, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var context = await ConnectAsync(studentId, "Student");

        Assert.True(context.Aborted);
        Assert.Empty(presence.Participants(classroom.Id));
    }

    [Fact]
    public async Task OnConnectedAsync_NoDisplayName_ConnectsUnderTheGenericName()
    {
        userProfiles
            .Setup(repository => repository.GetDisplayNameAsync(studentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        var context = await ConnectAsync(studentId, "Student");

        Assert.False(context.Aborted);
        Assert.Contains(
            presence.Participants(classroom.Id),
            p => p.UserId == studentId && p.DisplayName == $"Participant {studentId.ToString("N")[..4]}");
    }

    [Fact]
    public async Task OnConnectedAsync_SendsTheCurrentMediaGrantsToTheCaller()
    {
        mediaGrants
            .Setup(store => store.GetGrantedAsync(classroom.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync([studentId]);

        await ConnectAsync(studentId, "Student");

        var sent = Assert.Single(clients.To("caller", "MediaPermissionsUpdated"));
        Assert.Equal([studentId], (IReadOnlyCollection<Guid>)sent.Arguments[0]!);
    }

    [Fact]
    public async Task RaiseHand_RemovedButStillConnected_Throws()
    {
        var student = await ConnectAsync(studentId, "Student");
        blocks.Setup(store => store.IsBlockedAsync(classroom.Id, studentId, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await Assert.ThrowsAsync<HubException>(() => NewHub(student, studentId).RaiseHand());
        Assert.Empty(hands.Hands(classroom.Id));
    }

    [Fact]
    public async Task AllowParticipant_Moderator_LiftsTheBlockAndTellsTheClassroom()
    {
        var teacher = await ConnectAsync(teacherId, "Teacher");
        sender
            .Setup(s => s.Send(new AllowClassroomParticipantCommand(classroom.Id, studentId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(AllowClassroomParticipantResult.Success(wasBlocked: true));

        await NewHub(teacher, teacherId).AllowParticipant(studentId);

        var sent = Assert.Single(clients.To($"group:{GroupName}", "ParticipantAllowed"));
        Assert.Equal(studentId, sent.Arguments[0]);
    }

    [Fact]
    public async Task AllowParticipant_NotBlocked_Throws()
    {
        var teacher = await ConnectAsync(teacherId, "Teacher");
        sender
            .Setup(s => s.Send(It.IsAny<AllowClassroomParticipantCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(AllowClassroomParticipantResult.Success(wasBlocked: false));

        await Assert.ThrowsAsync<HubException>(() => NewHub(teacher, teacherId).AllowParticipant(studentId));
        Assert.Empty(clients.Named("ParticipantAllowed"));
    }

    [Fact]
    public async Task AllowParticipant_Student_Throws()
    {
        var student = await ConnectAsync(studentId, "Student");

        await Assert.ThrowsAsync<HubException>(() => NewHub(student, studentId).AllowParticipant(Guid.NewGuid()));
        sender.Verify(s => s.Send(It.IsAny<AllowClassroomParticipantCommand>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AllowMediaAndRevokeMedia_Moderator_SendTheCommandAndBroadcastTheGrants(bool allow)
    {
        var teacher = await ConnectAsync(teacherId, "Teacher");
        IReadOnlyCollection<Guid> granted = allow ? [studentId] : [];
        sender
            .Setup(s => s.Send(
                new SetParticipantMediaPermissionCommand(classroom.Id, studentId, allow),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(SetParticipantMediaPermissionResult.Success(granted));
        var hub = NewHub(teacher, teacherId);

        await (allow ? hub.AllowMedia(studentId) : hub.RevokeMedia(studentId));

        var sent = Assert.Single(clients.To($"group:{GroupName}", "MediaPermissionsUpdated"));
        Assert.Same(granted, sent.Arguments[0]);
    }

    [Fact]
    public async Task AllowMedia_CommandRefused_Throws()
    {
        var teacher = await ConnectAsync(teacherId, "Teacher");
        sender
            .Setup(s => s.Send(It.IsAny<SetParticipantMediaPermissionCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(SetParticipantMediaPermissionResult.Failure(SetParticipantMediaPermissionError.ParticipantNotStudent));

        await Assert.ThrowsAsync<HubException>(() => NewHub(teacher, teacherId).AllowMedia(Guid.NewGuid()));
        Assert.Empty(clients.To($"group:{GroupName}", "MediaPermissionsUpdated"));
    }

    [Fact]
    public async Task AllowMedia_Student_Throws()
    {
        var student = await ConnectAsync(studentId, "Student");

        await Assert.ThrowsAsync<HubException>(() => NewHub(student, studentId).AllowMedia(studentId));
        sender.Verify(s => s.Send(It.IsAny<SetParticipantMediaPermissionCommand>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task OnConnectedAsync_HistoryRefused_UndoesTheConnection()
    {
        sender
            .Setup(s => s.Send(It.IsAny<GetClassroomMessagesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetClassroomMessagesResult.Failure(GetClassroomMessagesError.Forbidden));

        var context = await ConnectAsync(studentId, "Student");

        Assert.True(context.Aborted);
        Assert.Empty(presence.Participants(classroom.Id));
        Assert.Empty(groups.Memberships);
        Assert.Equal(0, registry.Abort(classroom.Id, studentId));
    }

    [Fact]
    public async Task OnDisconnectedAsync_LastConnection_RemovesPresenceLowersTheHandAndAnnouncesTheLeave()
    {
        var context = await ConnectAsync(studentId, "Student");
        await NewHub(context, studentId).RaiseHand();

        await NewHub(context, studentId).OnDisconnectedAsync(null);

        Assert.Empty(presence.Participants(classroom.Id));
        Assert.Empty(hands.Hands(classroom.Id));
        Assert.Single(clients.To($"group:{GroupName}", "ParticipantLeft"));
        Assert.Equal(0, registry.Abort(classroom.Id, studentId));
    }

    [Fact]
    public async Task OnDisconnectedAsync_OtherConnectionStillOpen_KeepsTheParticipant()
    {
        var first = await ConnectAsync(studentId, "Student");
        await ConnectAsync(studentId, "Student");

        await NewHub(first, studentId).OnDisconnectedAsync(null);

        Assert.Contains(presence.Participants(classroom.Id), p => p.UserId == studentId);
        Assert.Empty(clients.Named("ParticipantLeft"));
    }

    private void ClassroomQueryReturns(GetLiveClassroomResult result) =>
        classroomQueryOverride = result;

    private async Task<FakeHubCallerContext> ConnectAsync(Guid userId, string role)
    {
        var context = new FakeHubCallerContext(userId, role, classroom.Id);
        await NewHub(context, userId).OnConnectedAsync();
        return context;
    }

    private ClassroomHub NewHub(FakeHubCallerContext context, Guid userId)
    {
        currentUser.SetupGet(user => user.IsAuthenticated).Returns(true);
        currentUser.SetupGet(user => user.UserId).Returns(userId);

        return new ClassroomHub(
            sender.Object,
            currentUser.Object,
            userProfiles.Object,
            presence,
            hands,
            blocks.Object,
            mediaGrants.Object,
            evictions.Object,
            registry,
            timeProvider.Object)
        {
            Context = context,
            Clients = clients,
            Groups = groups
        };
    }
}

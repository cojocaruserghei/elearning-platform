using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.LiveClassrooms;
using EducationPlatform.Application.LiveClassrooms.DTO;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Application.LiveClassrooms.UseCases.Commands.AllowClassroomParticipant;
using EducationPlatform.Application.LiveClassrooms.UseCases.Commands.RemoveClassroomParticipant;
using EducationPlatform.Application.LiveClassrooms.UseCases.Commands.SendClassroomMessage;
using EducationPlatform.Application.LiveClassrooms.UseCases.Commands.SetParticipantMediaPermission;
using EducationPlatform.Application.LiveClassrooms.UseCases.Commands.ShareClassroomMaterial;
using EducationPlatform.Application.LiveClassrooms.UseCases.Queries.GetClassroomMessages;
using EducationPlatform.Application.LiveClassrooms.UseCases.Queries.GetLiveClassroom;
using EducationPlatform.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace EducationPlatform.Api.Hubs;

[Authorize(Roles = "Admin,Teacher,Student")]
public sealed class ClassroomHub(
    ISender sender,
    ICurrentUser currentUser,
    IUserProfileRepository userProfileRepository,
    IClassroomPresenceStore presenceStore,
    IClassroomHandRaiseStore handRaiseStore,
    IClassroomBlockStore blockStore,
    IClassroomMediaGrantStore mediaGrantStore,
    IClassroomEvictionChannel evictionChannel,
    ClassroomConnectionRegistry connectionRegistry,
    TimeProvider timeProvider)
    : Hub
{
    // SignalR creates a new hub instance for every call, so the connection's state lives in
    // Context.Items (004 Gap 1).
    private static readonly object ConnectionKey = new();

    private ClassroomConnection? Connection
    {
        get => Context.Items.TryGetValue(ConnectionKey, out var value) ? value as ClassroomConnection : null;
        set => Context.Items[ConnectionKey] = value;
    }

    public override async Task OnConnectedAsync()
    {
        var httpContext = Context.GetHttpContext();

        if (httpContext is null ||
            !Guid.TryParse(
                Convert.ToString(httpContext.Request.RouteValues["classroomId"]),
                out var classroomId) ||
            classroomId == Guid.Empty ||
            !currentUser.IsAuthenticated ||
            currentUser.UserId is not Guid participantId)
        {
            Context.Abort();
            return;
        }

        var result = await sender.Send(new GetLiveClassroomQuery(classroomId), Context.ConnectionAborted);

        if (!result.Succeeded ||
            result.Classroom!.Status != LiveClassroomStatus.Open ||
            (!result.IsModerator &&
             await blockStore.IsBlockedAsync(classroomId, participantId, Context.ConnectionAborted)))
        {
            Context.Abort();
            return;
        }

        // 004 FR-004a: a missing display name doesn't refuse the connection.
        var displayName = ParticipantNames.Resolve(
            participantId,
            await userProfileRepository.GetDisplayNameAsync(participantId, Context.ConnectionAborted));

        var connection = new ClassroomConnection(classroomId, participantId, displayName, result.IsModerator);
        Connection = connection;
        connectionRegistry.Register(classroomId, participantId, Context);

        await Groups.AddToGroupAsync(Context.ConnectionId, GetGroupName(classroomId), Context.ConnectionAborted);

        var isFirstConnection = await presenceStore.AddConnectionAsync(
            classroomId,
            participantId,
            displayName,
            Context.ConnectionId,
            Context.ConnectionAborted);

        await Clients.Caller.SendAsync(
            "ParticipantsUpdated",
            await presenceStore.GetParticipantsAsync(classroomId, Context.ConnectionAborted),
            Context.ConnectionAborted);

        await Clients.Caller.SendAsync(
            "RaisedHandsUpdated",
            await handRaiseStore.GetRaisedHandsAsync(classroomId, Context.ConnectionAborted),
            Context.ConnectionAborted);

        await Clients.Caller.SendAsync(
            "MediaPermissionsUpdated",
            await mediaGrantStore.GetGrantedAsync(classroomId, Context.ConnectionAborted),
            Context.ConnectionAborted);

        if (isFirstConnection)
        {
            await Clients.OthersInGroup(GetGroupName(classroomId)).SendAsync(
                "ParticipantJoined",
                new ClassroomParticipant(participantId, displayName),
                Context.ConnectionAborted);
        }

        var historyResult = await sender.Send(
            new GetClassroomMessagesQuery(classroomId, 50),
            Context.ConnectionAborted);

        if (!historyResult.Succeeded)
        {
            await LeaveAsync(connection);
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, GetGroupName(classroomId));
            Context.Abort();
            return;
        }

        await Clients.Caller.SendAsync(
            "ChatHistoryReceived",
            historyResult.Messages,
            Context.ConnectionAborted);

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (Connection is { } connection)
        {
            await LeaveAsync(connection);
        }

        await base.OnDisconnectedAsync(exception);
    }

    public async Task SendMessage(string content)
    {
        var connection = RequireConnection();

        var result = await sender.Send(
            new SendClassroomMessageCommand(connection.ClassroomId, content),
            Context.ConnectionAborted);

        if (!result.Succeeded)
        {
            throw new HubException(result.Error switch
            {
                SendClassroomMessageError.Forbidden => "You are not allowed to send messages in this classroom.",
                SendClassroomMessageError.NotFound => "The classroom was not found.",
                SendClassroomMessageError.ClassroomClosed => "The classroom is closed.",
                _ => "Unable to send the message."
            });
        }

        await Clients.Group(GetGroupName(connection.ClassroomId)).SendAsync(
            "MessageReceived",
            result.Message,
            Context.ConnectionAborted);
    }

    /// <summary>The course's teacher shares a course material in the chat (017 contracts/classroom-hub.md).</summary>
    public async Task ShareMaterial(Guid materialId, string? content)
    {
        var connection = RequireConnection();

        var result = await sender.Send(
            new ShareClassroomMaterialCommand(connection.ClassroomId, materialId, content),
            Context.ConnectionAborted);

        if (!result.Succeeded)
        {
            throw new HubException(ShareMaterialErrorMessage(result.Error));
        }

        await Clients.Group(GetGroupName(connection.ClassroomId)).SendAsync(
            "MessageReceived",
            result.Message,
            Context.ConnectionAborted);
    }

    private static string ShareMaterialErrorMessage(ShareClassroomMaterialError? error) => error switch
    {
        ShareClassroomMaterialError.Forbidden => "Only the course's teacher can share documents.",
        ShareClassroomMaterialError.NotFound => "The classroom was not found.",
        ShareClassroomMaterialError.ClassroomClosed => "The classroom is closed.",
        ShareClassroomMaterialError.MaterialNotFound => "The document was not found.",
        ShareClassroomMaterialError.MaterialInOtherCourse => "The document belongs to another course.",
        ShareClassroomMaterialError.MaterialRejected => "The document was rejected.",
        ShareClassroomMaterialError.MaterialNotReady => "The document is still being checked. Share it when it's ready.",
        ShareClassroomMaterialError.MessageTooLong => "The message is too long.",
        _ => "Unable to share the document."
    };

    public async Task RaiseHand()
    {
        var connection = await RequireOpenClassroomAsync();

        var added = await handRaiseStore.RaiseHandAsync(
            connection.ClassroomId,
            connection.ParticipantId,
            connection.DisplayName,
            timeProvider.GetUtcNow(),
            Context.ConnectionAborted);

        if (added)
        {
            await BroadcastRaisedHandsAsync(connection.ClassroomId);
        }
    }

    public async Task LowerHand()
    {
        var connection = await RequireOpenClassroomAsync();

        var removed = await handRaiseStore.LowerHandAsync(
            connection.ClassroomId,
            connection.ParticipantId,
            Context.ConnectionAborted);

        if (removed)
        {
            await BroadcastRaisedHandsAsync(connection.ClassroomId);
        }
    }

    public async Task LowerParticipantHand(Guid participantId)
    {
        var connection = await RequireCurrentModeratorAsync(
            "Only teachers and admins can lower another participant's hand.");

        if (participantId == Guid.Empty)
        {
            throw new HubException("Invalid participant ID.");
        }

        var removed = await handRaiseStore.LowerHandAsync(
            connection.ClassroomId,
            participantId,
            Context.ConnectionAborted);

        if (removed)
        {
            await BroadcastRaisedHandsAsync(connection.ClassroomId);
        }
    }

    /// <summary>004 FR-011 and FR-011a: removes and blocks the participant, and closes their connections.</summary>
    public async Task RemoveParticipant(Guid participantId)
    {
        var connection = RequireConnection();
        RequireModerator(connection, "Only teachers and admins can remove participants.");

        var result = await sender.Send(
            new RemoveClassroomParticipantCommand(connection.ClassroomId, participantId),
            Context.ConnectionAborted);

        if (!result.Succeeded)
        {
            throw new HubException(result.Error switch
            {
                RemoveClassroomParticipantError.Forbidden => "Only teachers and admins can remove participants.",
                RemoveClassroomParticipantError.NotFound => "The classroom was not found.",
                RemoveClassroomParticipantError.ClassroomClosed => "The classroom is closed.",
                RemoveClassroomParticipantError.ParticipantNotFound => "The participant is not in this classroom.",
                RemoveClassroomParticipantError.CannotRemoveModerator => "A moderator can't be removed.",
                _ => "Unable to remove the participant."
            });
        }

        await Clients.User(participantId.ToString()).SendAsync(
            "ParticipantRemoved",
            connection.ClassroomId,
            Context.ConnectionAborted);

        await evictionChannel.PublishAsync(connection.ClassroomId, participantId, Context.ConnectionAborted);

        if (result.HandWasLowered)
        {
            await BroadcastRaisedHandsAsync(connection.ClassroomId);
        }

        if (result.MediaGrantWasRevoked)
        {
            await BroadcastMediaPermissionsAsync(
                connection.ClassroomId,
                await mediaGrantStore.GetGrantedAsync(connection.ClassroomId, Context.ConnectionAborted));
        }
    }

    /// <summary>004 FR-011a: lifts the block of a removed participant.</summary>
    public async Task AllowParticipant(Guid participantId)
    {
        var connection = RequireConnection();
        RequireModerator(connection, "Only teachers and admins can let a removed participant back in.");

        var result = await sender.Send(
            new AllowClassroomParticipantCommand(connection.ClassroomId, participantId),
            Context.ConnectionAborted);

        if (!result.Succeeded)
        {
            throw new HubException(result.Error switch
            {
                AllowClassroomParticipantError.NotFound => "The classroom was not found.",
                _ => "Only teachers and admins can let a removed participant back in."
            });
        }

        if (!result.WasBlocked)
        {
            throw new HubException("The participant is not removed from this classroom.");
        }

        await Clients.Group(GetGroupName(connection.ClassroomId)).SendAsync(
            "ParticipantAllowed",
            participantId,
            Context.ConnectionAborted);
    }

    /// <summary>004 FR-011b and FR-011c: lets a student publish audio, video and screen share.</summary>
    public Task AllowMedia(Guid participantId) => SetMediaPermissionAsync(participantId, canPublishMedia: true);

    /// <summary>004 FR-011b and FR-011c: takes the student's publishing back, stopping any screen share.</summary>
    public Task RevokeMedia(Guid participantId) => SetMediaPermissionAsync(participantId, canPublishMedia: false);

    public static string GetGroupName(Guid classroomId)
        => $"classroom-{classroomId:N}";

    private async Task SetMediaPermissionAsync(Guid participantId, bool canPublishMedia)
    {
        var connection = RequireConnection();
        RequireModerator(connection, "Only teachers and admins can change media permissions.");

        var result = await sender.Send(
            new SetParticipantMediaPermissionCommand(connection.ClassroomId, participantId, canPublishMedia),
            Context.ConnectionAborted);

        if (!result.Succeeded)
        {
            throw new HubException(result.Error switch
            {
                SetParticipantMediaPermissionError.Forbidden => "Only teachers and admins can change media permissions.",
                SetParticipantMediaPermissionError.NotFound => "The classroom was not found.",
                SetParticipantMediaPermissionError.ClassroomClosed => "The classroom is closed.",
                SetParticipantMediaPermissionError.ParticipantNotStudent =>
                    "Media permissions can only be changed for the course's students.",
                _ => "Unable to change the media permission."
            });
        }

        await BroadcastMediaPermissionsAsync(connection.ClassroomId, result.GrantedParticipantIds);
    }

    private async Task LeaveAsync(ClassroomConnection connection)
    {
        Connection = null;
        connectionRegistry.Unregister(Context.ConnectionId);

        var wasLastConnection = await presenceStore.RemoveConnectionAsync(
            connection.ClassroomId,
            connection.ParticipantId,
            Context.ConnectionId);

        if (!wasLastConnection)
        {
            return;
        }

        var handWasLowered = await handRaiseStore.LowerHandAsync(
            connection.ClassroomId,
            connection.ParticipantId);

        await Clients.Group(GetGroupName(connection.ClassroomId))
            .SendAsync("ParticipantLeft", connection.ParticipantId);

        if (handWasLowered)
        {
            await BroadcastRaisedHandsAsync(connection.ClassroomId);
        }
    }

    private ClassroomConnection RequireConnection() =>
        Connection ?? throw new HubException("You are not connected to a classroom.");

    private static void RequireModerator(ClassroomConnection connection, string message)
    {
        if (!connection.IsModerator)
        {
            throw new HubException(message);
        }
    }

    /// <summary>
    /// For moderator actions that no command checks: moderator status can change during a connection (the
    /// course's teacher replaced, an Admin demoted), so it is read again instead of trusted from connect time.
    /// </summary>
    private async Task<ClassroomConnection> RequireCurrentModeratorAsync(string message)
    {
        var connection = RequireConnection();
        RequireModerator(connection, message);

        var result = await sender.Send(
            new GetLiveClassroomQuery(connection.ClassroomId),
            Context.ConnectionAborted);

        if (!result.Succeeded || result.Classroom!.Status != LiveClassroomStatus.Open)
        {
            throw new HubException("The classroom is not available.");
        }

        if (!result.IsModerator)
        {
            throw new HubException(message);
        }

        return connection;
    }

    private async Task<ClassroomConnection> RequireOpenClassroomAsync()
    {
        var connection = RequireConnection();

        var result = await sender.Send(
            new GetLiveClassroomQuery(connection.ClassroomId),
            Context.ConnectionAborted);

        if (!result.Succeeded || result.Classroom!.Status != LiveClassroomStatus.Open)
        {
            throw new HubException("The classroom is not available.");
        }

        // A removed participant whose connection wasn't closed yet (004 FR-011a).
        if (!connection.IsModerator &&
            await blockStore.IsBlockedAsync(connection.ClassroomId, connection.ParticipantId, Context.ConnectionAborted))
        {
            throw new HubException("You were removed from this classroom.");
        }

        return connection;
    }

    private async Task BroadcastRaisedHandsAsync(Guid classroomId) =>
        await Clients.Group(GetGroupName(classroomId)).SendAsync(
            "RaisedHandsUpdated",
            await handRaiseStore.GetRaisedHandsAsync(classroomId, Context.ConnectionAborted),
            Context.ConnectionAborted);

    private Task BroadcastMediaPermissionsAsync(Guid classroomId, IReadOnlyCollection<Guid> grantedParticipantIds) =>
        Clients.Group(GetGroupName(classroomId)).SendAsync(
            "MediaPermissionsUpdated",
            grantedParticipantIds,
            Context.ConnectionAborted);

    private sealed record ClassroomConnection(
        Guid ClassroomId,
        Guid ParticipantId,
        string DisplayName,
        bool IsModerator);
}

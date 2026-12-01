using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.LiveClassrooms.DTO;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Application.LiveClassrooms.UseCases.Commands.SendClassroomMessage;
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
    ILiveKitRoomService liveKitRoomService,
    TimeProvider timeProvider)
    : Hub
{
    private Guid? _classroomId;
    private Guid? _participantId;
    private string? _displayName;

    public override async Task OnConnectedAsync()
    {
        var httpContext = Context.GetHttpContext();

        if (httpContext is null ||
            !Guid.TryParse(
                Convert.ToString(
                    httpContext.Request.RouteValues["classroomId"]),
                out var classroomId) ||
            classroomId == Guid.Empty ||
            !currentUser.IsAuthenticated ||
            currentUser.UserId is not Guid participantId)
        {
            Context.Abort();
            return;
        }

        var result = await sender.Send(
            new GetLiveClassroomQuery(classroomId),
            Context.ConnectionAborted);

        if (!result.IsSuccess ||
            result.Classroom is null ||
            result.Classroom.Status != LiveClassroomStatus.Open)
        {
            Context.Abort();
            return;
        }

        var displayName = await userProfileRepository.GetDisplayNameAsync(
            participantId,
            Context.ConnectionAborted);

        if (string.IsNullOrWhiteSpace(displayName))
        {
            Context.Abort();
            return;
        }

        _classroomId = classroomId;
        _participantId = participantId;
        _displayName = displayName;

        await Groups.AddToGroupAsync(
            Context.ConnectionId,
            GetGroupName(classroomId),
            Context.ConnectionAborted);

        var isFirstConnection = await presenceStore.AddConnectionAsync(
            classroomId,
            participantId,
            displayName,
            Context.ConnectionId,
            Context.ConnectionAborted);

        var participants = await presenceStore.GetParticipantsAsync(
            classroomId,
            Context.ConnectionAborted);

        await Clients.Caller.SendAsync(
            "ParticipantsUpdated",
            participants,
            Context.ConnectionAborted);

        var raisedHands = await handRaiseStore.GetRaisedHandsAsync(
            classroomId,
            Context.ConnectionAborted);

        await Clients.Caller.SendAsync(
            "RaisedHandsUpdated",
            raisedHands,
            Context.ConnectionAborted);

        if (isFirstConnection)
        {
            await Clients.OthersInGroup(GetGroupName(classroomId))
                .SendAsync(
                    "ParticipantJoined",
                    new ClassroomParticipant(participantId, displayName),
                    Context.ConnectionAborted);
        }

        var historyResult = await sender.Send(
            new GetClassroomMessagesQuery(classroomId, 50),
            Context.ConnectionAborted);

        if (!historyResult.IsSuccess)
        {
            var wasLastConnection = await presenceStore.RemoveConnectionAsync(
                classroomId,
                participantId,
                Context.ConnectionId);

            await Groups.RemoveFromGroupAsync(
                Context.ConnectionId,
                GetGroupName(classroomId));

            _classroomId = null;
            _participantId = null;
            _displayName = null;

            if (wasLastConnection)
            {
                var handWasLowered = await handRaiseStore.LowerHandAsync(
                    classroomId,
                    participantId);

                await Clients.Group(GetGroupName(classroomId))
                    .SendAsync(
                        "ParticipantLeft",
                        participantId);

                if (handWasLowered)
                {
                    await BroadcastRaisedHandsAsync(classroomId);
                }
            }

            Context.Abort();
            return;
        }

        await Clients.Caller.SendAsync(
            "ChatHistoryReceived",
            historyResult.Messages,
            Context.ConnectionAborted);

        await base.OnConnectedAsync();
    }

    public async Task RemoveParticipant(Guid participantId)
    {
        var classroomId = await GetActiveClassroomIdAsync();

        var isModerator =
            Context.User?.IsInRole("Admin") == true ||
            Context.User?.IsInRole("Teacher") == true;

        if (!isModerator)
            throw new HubException(
                "Only teachers and admins can remove participants.");

        if (participantId == Guid.Empty)
            throw new HubException("Invalid participant ID.");

        var participants = await presenceStore.GetParticipantsAsync(
            classroomId,
            Context.ConnectionAborted);

        if (!participants.Any(p => p.UserId == participantId))
            throw new HubException(
                "The participant is not in this classroom.");

        await liveKitRoomService.RemoveParticipantAsync(
            classroomId,
            participantId,
            Context.ConnectionAborted);

        var handWasLowered = await handRaiseStore.LowerHandAsync(
            classroomId,
            participantId,
            Context.ConnectionAborted);

        if (handWasLowered)
        {
            await BroadcastRaisedHandsAsync(classroomId);
        }

        await Clients.User(participantId.ToString())
            .SendAsync(
                "ParticipantRemoved",
                classroomId,
                Context.ConnectionAborted);
    }


    public async Task RaiseHand()
    {
        var classroomId = await GetActiveClassroomIdAsync();
        var participantId = GetConnectedParticipantId();

        if (string.IsNullOrWhiteSpace(_displayName))
            throw new HubException("Participant display name is missing.");

        var added = await handRaiseStore.RaiseHandAsync(
            classroomId,
            participantId,
            _displayName,
            timeProvider.GetUtcNow(),
            Context.ConnectionAborted);

        if (!added)
            return;

        await BroadcastRaisedHandsAsync(classroomId);
    }

    public async Task LowerHand()
    {
        var classroomId = await GetActiveClassroomIdAsync();
        var participantId = GetConnectedParticipantId();

        var removed = await handRaiseStore.LowerHandAsync(
            classroomId,
            participantId,
            Context.ConnectionAborted);

        if (!removed)
            return;

        await BroadcastRaisedHandsAsync(classroomId);
    }

    private Guid GetConnectedParticipantId()
    {
        if (_participantId is not Guid participantId ||
            currentUser.UserId != participantId)
        {
            throw new HubException(
                "You are not connected to a classroom.");
        }

        return participantId;
    }

    private async Task<Guid> GetActiveClassroomIdAsync()
    {
        if (_classroomId is not Guid classroomId)
            throw new HubException(
                "You are not connected to a classroom.");

        var result = await sender.Send(
            new GetLiveClassroomQuery(classroomId),
            Context.ConnectionAborted);

        if (!result.IsSuccess ||
            result.Classroom is null ||
            result.Classroom.Status != LiveClassroomStatus.Open)
        {
            throw new HubException(
                "The classroom is not available.");
        }

        return classroomId;
    }

    private async Task BroadcastRaisedHandsAsync(Guid classroomId)
    {
        var raisedHands = await handRaiseStore.GetRaisedHandsAsync(
            classroomId,
            Context.ConnectionAborted);

        await Clients.Group(GetGroupName(classroomId))
            .SendAsync(
                "RaisedHandsUpdated",
                raisedHands,
                Context.ConnectionAborted);
    }

    public async Task LowerParticipantHand(Guid participantId)
    {
        var classroomId = await GetActiveClassroomIdAsync();

        var isModerator =
            Context.User?.IsInRole("Admin") == true ||
            Context.User?.IsInRole("Teacher") == true;

        if (!isModerator)
            throw new HubException(
                "Only teachers and admins can lower another participant's hand.");

        if (participantId == Guid.Empty)
            throw new HubException("Invalid participant ID.");

        var removed = await handRaiseStore.LowerHandAsync(
            classroomId,
            participantId,
            Context.ConnectionAborted);

        if (!removed)
            return;

        await BroadcastRaisedHandsAsync(classroomId);
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (_classroomId is Guid classroomId &&
            _participantId is Guid participantId)
        {
            var wasLastConnection = await presenceStore.RemoveConnectionAsync(
                classroomId,
                participantId,
                Context.ConnectionId);

            if (wasLastConnection)
            {
                var handWasLowered = await handRaiseStore.LowerHandAsync(
                    classroomId,
                    participantId);

                await Clients.Group(GetGroupName(classroomId))
                    .SendAsync("ParticipantLeft", participantId);

                if (handWasLowered)
                {
                    await BroadcastRaisedHandsAsync(classroomId);
                }
            }
        }

        await base.OnDisconnectedAsync(exception);
    }

    public async Task SendMessage(string content)
    {
        if (_classroomId is not Guid classroomId ||
            _participantId is not Guid participantId ||
            currentUser.UserId != participantId)
        {
            throw new HubException("You are not connected to a classroom.");
        }

        var result = await sender.Send(
            new SendClassroomMessageCommand(classroomId, content),
            Context.ConnectionAborted);

        if (!result.IsSuccess)
        {
            var errorMessage = result.Error switch
            {
                SendClassroomMessageError.Forbidden =>
                    "You are not authorized to send messages in this classroom.",

                SendClassroomMessageError.NotFound =>
                    "The classroom was not found.",

                SendClassroomMessageError.ClassroomClosed =>
                    "The classroom is closed.",

                _ => "Unable to send the message."
            };

            throw new HubException(errorMessage);
        }

        await Clients.Group(GetGroupName(classroomId))
            .SendAsync(
                "MessageReceived",
                result.Message,
                Context.ConnectionAborted);
    }

    public static string GetGroupName(Guid classroomId)
        => $"classroom-{classroomId:N}";


}

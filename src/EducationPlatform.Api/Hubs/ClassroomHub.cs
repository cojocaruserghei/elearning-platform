using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.LiveClassrooms.DTO;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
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
    IClassroomPresenceStore presenceStore)
    : Hub
{
    private Guid? _classroomId;
    private Guid? _participantId;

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

        if (isFirstConnection)
        {
            await Clients.OthersInGroup(GetGroupName(classroomId))
                .SendAsync(
                    "ParticipantJoined",
                    new ClassroomParticipant(participantId, displayName),
                    Context.ConnectionAborted);
        }

        await base.OnConnectedAsync();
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
                await Clients.Group(GetGroupName(classroomId))
                    .SendAsync(
                        "ParticipantLeft",
                        participantId);
            }
        }

        await base.OnDisconnectedAsync(exception);
    }

    public static string GetGroupName(Guid classroomId)
        => $"classroom-{classroomId:N}";
}

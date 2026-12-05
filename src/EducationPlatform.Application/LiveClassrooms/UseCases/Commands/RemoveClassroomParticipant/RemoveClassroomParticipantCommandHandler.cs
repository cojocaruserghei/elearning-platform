using EducationPlatform.Application.LiveClassrooms.Access;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Commands.RemoveClassroomParticipant;

/// <summary>
/// 004 FR-011 and FR-011a: a moderator removes a connected participant. The participant is blocked
/// first, so a rejoin racing the removal is refused, then taken out of the LiveKit room. The hub closes
/// their connections.
/// </summary>
public sealed class RemoveClassroomParticipantCommandHandler(
    IClassroomAccessService accessService,
    IClassroomPresenceStore presenceStore,
    IClassroomBlockStore blockStore,
    IClassroomMediaGrantStore mediaGrantStore,
    IClassroomHandRaiseStore handRaiseStore,
    ILiveKitRoomService liveKitRoomService)
    : IRequestHandler<RemoveClassroomParticipantCommand, RemoveClassroomParticipantResult>
{
    public async Task<RemoveClassroomParticipantResult> Handle(
        RemoveClassroomParticipantCommand request,
        CancellationToken cancellationToken)
    {
        var accessResult = await accessService.CheckAsync(request.ClassroomId, cancellationToken);

        if (!accessResult.Succeeded)
        {
            return RemoveClassroomParticipantResult.Failure(
                accessResult.Error == ClassroomAccessError.NotFound
                    ? RemoveClassroomParticipantError.NotFound
                    : RemoveClassroomParticipantError.Forbidden);
        }

        var access = accessResult.Access!;

        if (!access.IsModerator)
        {
            return RemoveClassroomParticipantResult.Failure(RemoveClassroomParticipantError.Forbidden);
        }

        if (access.Classroom.Status != LiveClassroomStatus.Open)
        {
            return RemoveClassroomParticipantResult.Failure(RemoveClassroomParticipantError.ClassroomClosed);
        }

        if (request.ParticipantId == access.UserId || request.ParticipantId == access.Course.TeacherId)
        {
            return RemoveClassroomParticipantResult.Failure(RemoveClassroomParticipantError.CannotRemoveModerator);
        }

        var classroomId = access.Classroom.Id;
        var participants = await presenceStore.GetParticipantsAsync(classroomId, cancellationToken);

        if (participants.All(participant => participant.UserId != request.ParticipantId))
        {
            return RemoveClassroomParticipantResult.Failure(RemoveClassroomParticipantError.ParticipantNotFound);
        }

        await blockStore.BlockAsync(classroomId, request.ParticipantId, cancellationToken);

        var mediaGrantWasRevoked = await mediaGrantStore.RevokeAsync(
            classroomId,
            request.ParticipantId,
            cancellationToken);

        await liveKitRoomService.RemoveParticipantAsync(classroomId, request.ParticipantId, cancellationToken);

        var handWasLowered = await handRaiseStore.LowerHandAsync(
            classroomId,
            request.ParticipantId,
            cancellationToken);

        return RemoveClassroomParticipantResult.Success(handWasLowered, mediaGrantWasRevoked);
    }
}

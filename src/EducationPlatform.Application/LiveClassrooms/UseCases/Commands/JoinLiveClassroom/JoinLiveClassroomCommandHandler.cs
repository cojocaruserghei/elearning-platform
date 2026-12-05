using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Access;
using EducationPlatform.Application.LiveClassrooms.DTO;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Commands.JoinLiveClassroom;

/// <summary>
/// 004 FR-004: issues the LiveKit token. Removed participants are refused (FR-011a), and students may
/// publish media only with a moderator's grant (FR-011b).
/// </summary>
public sealed class JoinLiveClassroomCommandHandler(
    IClassroomAccessService accessService,
    IClassroomBlockStore blockStore,
    IClassroomMediaGrantStore mediaGrantStore,
    IUserProfileRepository userProfileRepository,
    IClassroomConnectionTokenProvider tokenProvider)
    : IRequestHandler<JoinLiveClassroomCommand, JoinLiveClassroomResult>
{
    public async Task<JoinLiveClassroomResult> Handle(
        JoinLiveClassroomCommand request,
        CancellationToken cancellationToken)
    {
        var accessResult = await accessService.CheckAsync(request.ClassroomId, cancellationToken);

        if (!accessResult.Succeeded)
        {
            return JoinLiveClassroomResult.Failure(
                accessResult.Error == ClassroomAccessError.NotFound
                    ? JoinLiveClassroomError.NotFound
                    : JoinLiveClassroomError.Forbidden);
        }

        var access = accessResult.Access!;
        var classroomId = access.Classroom.Id;

        if (access.Classroom.Status != LiveClassroomStatus.Open)
        {
            return JoinLiveClassroomResult.Failure(JoinLiveClassroomError.ClassroomClosed);
        }

        if (!access.IsModerator &&
            await blockStore.IsBlockedAsync(classroomId, access.UserId, cancellationToken))
        {
            return JoinLiveClassroomResult.Failure(JoinLiveClassroomError.ParticipantRemoved);
        }

        var canPublishMedia = access.IsModerator ||
            await mediaGrantStore.IsGrantedAsync(classroomId, access.UserId, cancellationToken);

        var displayName = ParticipantNames.Resolve(
            access.UserId,
            await userProfileRepository.GetDisplayNameAsync(access.UserId, cancellationToken));

        var connection = await tokenProvider.GenerateAsync(
            classroomId,
            access.UserId,
            displayName,
            access.IsModerator,
            canPublishMedia,
            cancellationToken);

        return JoinLiveClassroomResult.Success(new ClassroomJoin(
            connection,
            access.UserId,
            displayName,
            access.IsModerator,
            canPublishMedia));
    }
}

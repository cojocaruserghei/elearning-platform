using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Access;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Domain.Enums;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Commands.WatchLiveClassroom;

/// <summary>
/// 016 US3: issues a hidden, subscribe-only pass to an Admin (research R4). The Admin never appears in
/// presence or the participant list. Only the user and classroom ids are logged, never the pass (R13).
/// </summary>
public sealed class WatchLiveClassroomCommandHandler(
    ICurrentUser currentUser,
    IClassroomAccessService accessService,
    IUserProfileRepository userProfileRepository,
    IClassroomConnectionTokenProvider tokenProvider,
    ILogger<WatchLiveClassroomCommandHandler> logger)
    : IRequestHandler<WatchLiveClassroomCommand, WatchLiveClassroomResult>
{
    public async Task<WatchLiveClassroomResult> Handle(
        WatchLiveClassroomCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not Guid userId || !currentUser.IsInRole("Admin"))
        {
            return WatchLiveClassroomResult.Failure(WatchLiveClassroomError.Forbidden);
        }

        var accessResult = await accessService.CheckAsync(request.ClassroomId, cancellationToken);

        if (!accessResult.Succeeded)
        {
            return WatchLiveClassroomResult.Failure(
                accessResult.Error == ClassroomAccessError.NotFound
                    ? WatchLiveClassroomError.NotFound
                    : WatchLiveClassroomError.Forbidden);
        }

        var access = accessResult.Access!;

        if (access.Classroom.Status != LiveClassroomStatus.Open)
        {
            return WatchLiveClassroomResult.Failure(WatchLiveClassroomError.ClassroomClosed);
        }

        var displayName = ParticipantNames.Resolve(
            userId,
            await userProfileRepository.GetDisplayNameAsync(userId, cancellationToken));

        var connection = await tokenProvider.GenerateObserverAsync(
            access.Classroom.Id,
            userId,
            displayName,
            cancellationToken);

        logger.LogInformation(
            "Admin {UserId} started watching classroom {ClassroomId}",
            userId,
            access.Classroom.Id);

        return WatchLiveClassroomResult.Success(new ClassroomWatch(
            connection,
            access.Classroom.Id,
            access.Course.Id,
            access.Session.Id,
            access.Course.Title,
            access.Session.Title,
            access.Classroom.CreatedAt));
    }
}

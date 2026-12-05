using EducationPlatform.Application.LiveClassrooms.Access;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using MediatR;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Commands.AllowClassroomParticipant;

/// <summary>004 FR-011a: a moderator of the classroom lifts a removed participant's block.</summary>
public sealed class AllowClassroomParticipantCommandHandler(
    IClassroomAccessService accessService,
    IClassroomBlockStore blockStore)
    : IRequestHandler<AllowClassroomParticipantCommand, AllowClassroomParticipantResult>
{
    public async Task<AllowClassroomParticipantResult> Handle(
        AllowClassroomParticipantCommand request,
        CancellationToken cancellationToken)
    {
        var accessResult = await accessService.CheckAsync(request.ClassroomId, cancellationToken);

        if (!accessResult.Succeeded)
        {
            return AllowClassroomParticipantResult.Failure(
                accessResult.Error == ClassroomAccessError.NotFound
                    ? AllowClassroomParticipantError.NotFound
                    : AllowClassroomParticipantError.Forbidden);
        }

        if (!accessResult.Access!.IsModerator)
        {
            return AllowClassroomParticipantResult.Failure(AllowClassroomParticipantError.Forbidden);
        }

        var wasBlocked = await blockStore.UnblockAsync(
            request.ClassroomId,
            request.ParticipantId,
            cancellationToken);

        return AllowClassroomParticipantResult.Success(wasBlocked);
    }
}

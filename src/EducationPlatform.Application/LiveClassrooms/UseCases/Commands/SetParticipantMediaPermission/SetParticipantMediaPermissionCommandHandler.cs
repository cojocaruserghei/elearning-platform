using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Access;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Commands.SetParticipantMediaPermission;

/// <summary>
/// 004 FR-011b and FR-011c: a moderator allows a student to publish audio, video and screen share, or
/// takes that back. The grant is kept for rejoins in the same classroom and applied at once to the
/// student's LiveKit session, if they have one. Moderators always may publish, so they can't be targeted.
/// </summary>
public sealed class SetParticipantMediaPermissionCommandHandler(
    IClassroomAccessService accessService,
    IEnrollmentRepository enrollmentRepository,
    IClassroomMediaGrantStore mediaGrantStore,
    ILiveKitRoomService liveKitRoomService)
    : IRequestHandler<SetParticipantMediaPermissionCommand, SetParticipantMediaPermissionResult>
{
    public async Task<SetParticipantMediaPermissionResult> Handle(
        SetParticipantMediaPermissionCommand request,
        CancellationToken cancellationToken)
    {
        var accessResult = await accessService.CheckAsync(request.ClassroomId, cancellationToken);

        if (!accessResult.Succeeded)
        {
            return SetParticipantMediaPermissionResult.Failure(
                accessResult.Error == ClassroomAccessError.NotFound
                    ? SetParticipantMediaPermissionError.NotFound
                    : SetParticipantMediaPermissionError.Forbidden);
        }

        var access = accessResult.Access!;

        if (!access.IsModerator)
        {
            return SetParticipantMediaPermissionResult.Failure(SetParticipantMediaPermissionError.Forbidden);
        }

        if (access.Classroom.Status != LiveClassroomStatus.Open)
        {
            return SetParticipantMediaPermissionResult.Failure(SetParticipantMediaPermissionError.ClassroomClosed);
        }

        if (request.ParticipantId == access.UserId ||
            request.ParticipantId == access.Course.TeacherId ||
            !await IsActiveStudentAsync(access.Course.Id, request.ParticipantId, cancellationToken))
        {
            return SetParticipantMediaPermissionResult.Failure(SetParticipantMediaPermissionError.ParticipantNotStudent);
        }

        var classroomId = access.Classroom.Id;

        if (request.CanPublishMedia)
        {
            await mediaGrantStore.GrantAsync(classroomId, request.ParticipantId, cancellationToken);
        }
        else
        {
            await mediaGrantStore.RevokeAsync(classroomId, request.ParticipantId, cancellationToken);
        }

        // False when the student isn't in the LiveKit room: the stored grant applies when they join.
        await liveKitRoomService.UpdateMediaPermissionAsync(
            classroomId,
            request.ParticipantId,
            request.CanPublishMedia,
            cancellationToken);

        var granted = await mediaGrantStore.GetGrantedAsync(classroomId, cancellationToken);

        return SetParticipantMediaPermissionResult.Success(granted);
    }

    private async Task<bool> IsActiveStudentAsync(
        Guid courseId,
        Guid participantId,
        CancellationToken cancellationToken)
    {
        var enrollment = await enrollmentRepository.GetByCourseAndStudentAsync(
            courseId,
            participantId,
            cancellationToken);

        return enrollment?.Status == EnrollmentStatus.Active;
    }
}

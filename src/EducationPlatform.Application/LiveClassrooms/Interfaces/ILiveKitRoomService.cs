namespace EducationPlatform.Application.LiveClassrooms.Interfaces;

public interface ILiveKitRoomService
{
    Task RemoveParticipantAsync(
        Guid classroomId,
        Guid participantId,
        CancellationToken cancellationToken = default);
}

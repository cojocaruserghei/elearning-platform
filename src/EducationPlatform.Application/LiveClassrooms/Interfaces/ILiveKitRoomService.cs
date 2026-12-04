namespace EducationPlatform.Application.LiveClassrooms.Interfaces;

public interface ILiveKitRoomService
{
    Task RemoveParticipantAsync(
        Guid classroomId,
        Guid participantId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes the classroom's LiveKit room. A room that doesn't exist counts as deleted.
    /// </summary>
    Task DeleteRoomAsync(
        Guid classroomId,
        CancellationToken cancellationToken = default);
}

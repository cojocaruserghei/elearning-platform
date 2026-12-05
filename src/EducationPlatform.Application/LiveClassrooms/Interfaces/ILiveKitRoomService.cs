namespace EducationPlatform.Application.LiveClassrooms.Interfaces;

public interface ILiveKitRoomService
{
    Task RemoveParticipantAsync(
        Guid classroomId,
        Guid participantId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Changes what a participant in the room may publish: audio, video and screen share, or nothing
    /// (004 FR-011b and FR-011c).
    /// </summary>
    /// <returns>False when the participant isn't in the LiveKit room.</returns>
    Task<bool> UpdateMediaPermissionAsync(
        Guid classroomId,
        Guid participantId,
        bool canPublishMedia,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes the classroom's LiveKit room. A room that doesn't exist counts as deleted.
    /// </summary>
    Task DeleteRoomAsync(
        Guid classroomId,
        CancellationToken cancellationToken = default);
}

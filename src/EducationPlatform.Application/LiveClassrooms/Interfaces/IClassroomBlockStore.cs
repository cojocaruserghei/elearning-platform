namespace EducationPlatform.Application.LiveClassrooms.Interfaces;

/// <summary>
/// Participants removed from a classroom (004 FR-011a). The block applies to that classroom only, and
/// it's cleared when the classroom closes.
/// </summary>
public interface IClassroomBlockStore
{
    Task BlockAsync(
        Guid classroomId,
        Guid participantId,
        CancellationToken cancellationToken = default);

    /// <returns>True when the participant was blocked.</returns>
    Task<bool> UnblockAsync(
        Guid classroomId,
        Guid participantId,
        CancellationToken cancellationToken = default);

    Task<bool> IsBlockedAsync(
        Guid classroomId,
        Guid participantId,
        CancellationToken cancellationToken = default);

    Task ClearAsync(
        Guid classroomId,
        CancellationToken cancellationToken = default);
}

namespace EducationPlatform.Application.LiveClassrooms.Interfaces;

/// <summary>
/// Students a moderator allowed to publish audio, video and screen share (004 FR-011b and FR-011c). The
/// grant outlives a rejoin and is cleared when the classroom closes.
/// </summary>
public interface IClassroomMediaGrantStore
{
    /// <returns>True when the grant is new.</returns>
    Task<bool> GrantAsync(
        Guid classroomId,
        Guid participantId,
        CancellationToken cancellationToken = default);

    /// <returns>True when there was a grant to take back.</returns>
    Task<bool> RevokeAsync(
        Guid classroomId,
        Guid participantId,
        CancellationToken cancellationToken = default);

    Task<bool> IsGrantedAsync(
        Guid classroomId,
        Guid participantId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Guid>> GetGrantedAsync(
        Guid classroomId,
        CancellationToken cancellationToken = default);

    Task ClearAsync(
        Guid classroomId,
        CancellationToken cancellationToken = default);
}

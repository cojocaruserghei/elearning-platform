using EducationPlatform.Application.LiveClassrooms.DTO;

namespace EducationPlatform.Application.LiveClassrooms.Interfaces;

public interface IClassroomHandRaiseStore
{
    Task<bool> RaiseHandAsync(
        Guid classroomId,
        Guid participantId,
        string displayName,
        DateTimeOffset raisedAt,
        CancellationToken cancellationToken = default);

    Task<bool> LowerHandAsync(
        Guid classroomId,
        Guid participantId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<RaisedHand>> GetRaisedHandsAsync(
        Guid classroomId,
        CancellationToken cancellationToken = default);

    Task ClearAsync(
        Guid classroomId,
        CancellationToken cancellationToken = default);
}

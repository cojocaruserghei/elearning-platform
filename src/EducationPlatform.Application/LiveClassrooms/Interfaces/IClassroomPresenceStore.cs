using EducationPlatform.Application.LiveClassrooms.DTO;

namespace EducationPlatform.Application.LiveClassrooms.Interfaces;

public interface IClassroomPresenceStore
{
    Task<bool> AddConnectionAsync(
        Guid classroomId,
        Guid participantId,
        string displayName,
        string connectionId,
        CancellationToken cancellationToken = default);

    Task<bool> RemoveConnectionAsync(
        Guid classroomId,
        Guid participantId,
        string connectionId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<ClassroomParticipant>> GetParticipantsAsync(
        Guid classroomId,
        CancellationToken cancellationToken = default);
}

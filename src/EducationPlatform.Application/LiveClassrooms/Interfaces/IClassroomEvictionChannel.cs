namespace EducationPlatform.Application.LiveClassrooms.Interfaces;

/// <summary>
/// Tells every API instance to close a removed participant's classroom connections (004 FR-011a).
/// </summary>
public interface IClassroomEvictionChannel
{
    Task PublishAsync(
        Guid classroomId,
        Guid participantId,
        CancellationToken cancellationToken = default);

    Task SubscribeAsync(
        Func<Guid, Guid, Task> onEviction,
        CancellationToken cancellationToken = default);
}

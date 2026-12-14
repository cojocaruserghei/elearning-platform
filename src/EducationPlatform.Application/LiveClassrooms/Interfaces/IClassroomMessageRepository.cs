using EducationPlatform.Application.LiveClassrooms.DTO;
using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.LiveClassrooms.Interfaces;

public interface IClassroomMessageRepository
{
    Task AddAsync(
        ClassroomMessage message,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ClassroomMessage>> GetRecentAsync(
        Guid classroomId,
        int limit,
        CancellationToken cancellationToken = default);

    /// <summary>One page of the classroom's messages, oldest first, and the total count.</summary>
    Task<(IReadOnlyList<ClassroomMessage> Items, int TotalCount)> GetPageAsync(
        Guid classroomId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>Not tracked. One message of any classroom (029).</summary>
    Task<ClassroomMessage?> GetByIdAsync(Guid messageId, CancellationToken cancellationToken = default);

    /// <summary>
    /// How many messages of the classroom come before this one in the order of <see cref="GetPageAsync"/>, or
    /// null when it isn't in the classroom (029 research R8).
    /// </summary>
    Task<int?> GetPositionAsync(
        Guid classroomId,
        Guid messageId,
        CancellationToken cancellationToken = default);

    /// <summary>The cards of the given materials that still exist, by material ID (017).</summary>
    Task<IReadOnlyDictionary<Guid, SharedMaterialCard>> GetSharedMaterialCardsAsync(
        IReadOnlyCollection<Guid> materialIds,
        CancellationToken cancellationToken = default);

    /// <summary>The Open classrooms with a message that shared the material (017 research R4).</summary>
    Task<IReadOnlyList<Guid>> GetOpenClassroomIdsSharingAsync(
        Guid materialId,
        CancellationToken cancellationToken = default);

    /// <summary>The classroom's first <paramref name="max"/> messages, oldest first (013 chat replay).</summary>
    Task<IReadOnlyList<ClassroomMessage>> GetForReplayAsync(
        Guid classroomId,
        int max,
        CancellationToken cancellationToken = default);
}

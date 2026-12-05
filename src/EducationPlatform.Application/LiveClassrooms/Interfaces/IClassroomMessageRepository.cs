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
}

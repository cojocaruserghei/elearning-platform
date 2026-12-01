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
}

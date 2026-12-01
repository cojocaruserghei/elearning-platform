using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.LiveClassrooms.Interfaces;

public interface ILiveClassroomRepository
{
    Task<LiveClassroom?> GetByCourseSessionIdAsync(
        Guid courseSessionId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        LiveClassroom classroom,
        CancellationToken cancellationToken = default);

    Task<LiveClassroom?> GetByIdAsync(
        Guid classroomId,
        CancellationToken cancellationToken = default);
}

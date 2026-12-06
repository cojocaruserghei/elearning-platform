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

    /// <summary>The Open classrooms of the course's sessions (017 research R6).</summary>
    Task<IReadOnlyList<LiveClassroom>> GetOpenByCourseIdAsync(
        Guid courseId,
        CancellationToken cancellationToken = default);
}

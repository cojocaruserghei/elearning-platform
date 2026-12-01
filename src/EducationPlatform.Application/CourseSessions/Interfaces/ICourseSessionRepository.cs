using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.CourseSessions.Interfaces;

public interface ICourseSessionRepository
{
    Task AddAsync(
        CourseSession session,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CourseSession>> GetByCourseAsync(
        Guid courseId,
        CancellationToken cancellationToken = default);

    Task<CourseSession?> GetByIdAsync(
        Guid sessionId,
        CancellationToken cancellationToken = default);
}

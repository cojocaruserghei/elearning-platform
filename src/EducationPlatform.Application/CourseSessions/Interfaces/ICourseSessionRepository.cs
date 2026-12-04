using EducationPlatform.Application.CourseSessions.DTO;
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

    /// <summary>
    /// Returns the course's sessions tracked for changes, unlike <see cref="GetByCourseAsync"/>.
    /// </summary>
    Task<IReadOnlyList<CourseSession>> GetByCourseForUpdateAsync(
        Guid courseId,
        CancellationToken cancellationToken = default);

    Task<CourseSession?> GetByIdAsync(
        Guid sessionId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CourseSessionWithCourse>> GetAllWithCoursesAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CourseSessionWithCourse>> GetByTeacherWithCoursesAsync(
        Guid teacherId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CourseSessionWithCourse>> GetByStudentWithCoursesAsync(
        Guid studentId,
        CancellationToken cancellationToken = default);
}

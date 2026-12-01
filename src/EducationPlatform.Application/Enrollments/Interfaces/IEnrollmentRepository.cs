using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Enrollments.Interfaces;

public interface IEnrollmentRepository
{
    Task<Enrollment?> GetByCourseAndStudentAsync(
        Guid courseId,
        Guid studentId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Enrollment>> GetByStudentAsync(
        Guid studentId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        Enrollment enrollment,
        CancellationToken cancellationToken = default);
}

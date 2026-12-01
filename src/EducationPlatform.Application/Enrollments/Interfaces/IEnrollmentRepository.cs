using EducationPlatform.Application.Enrollments.DTO;
using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Enrollments.Interfaces;

public interface IEnrollmentRepository
{
    Task<Enrollment?> GetByCourseAndStudentAsync(
        Guid courseId,
        Guid studentId,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<EnrollmentWithCourse> Items, int TotalCount)>
        GetByStudentAsync(
            Guid studentId,
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default);

    Task AddAsync(
        Enrollment enrollment,
        CancellationToken cancellationToken = default);
}

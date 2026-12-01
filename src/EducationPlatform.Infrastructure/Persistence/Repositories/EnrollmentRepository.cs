using EducationPlatform.Application.Enrollments.DTO;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.Infrastructure.Persistence.Repositories;

public sealed class EnrollmentRepository(
    EducationPlatformDbContext dbContext)
    : IEnrollmentRepository
{
    public Task<Enrollment?> GetByCourseAndStudentAsync(
        Guid courseId,
        Guid studentId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Enrollments
            .SingleOrDefaultAsync(
                enrollment =>
                    enrollment.CourseId == courseId &&
                    enrollment.StudentId == studentId,
                cancellationToken);
    }

    public async Task<IReadOnlyList<EnrollmentWithCourse>> GetByStudentAsync(
        Guid studentId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Enrollments
            .AsNoTracking()
            .Where(enrollment => enrollment.StudentId == studentId)
            .OrderByDescending(enrollment => enrollment.EnrolledAt)
            .Select(enrollment => new EnrollmentWithCourse(
                enrollment,
                enrollment.Course.Title,
                enrollment.Course.Description))
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        Enrollment enrollment,
        CancellationToken cancellationToken = default)
    {
        await dbContext.Enrollments.AddAsync(
            enrollment,
            cancellationToken);
    }
}

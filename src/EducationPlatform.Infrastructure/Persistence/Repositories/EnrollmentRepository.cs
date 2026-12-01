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

    public async Task<(IReadOnlyList<EnrollmentWithCourse> Items, int TotalCount)>
        GetByStudentAsync(
            Guid studentId,
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default)
    {
        var query = dbContext.Enrollments
            .AsNoTracking()
            .Where(enrollment => enrollment.StudentId == studentId);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(enrollment => enrollment.EnrolledAt)
            .ThenBy(enrollment => enrollment.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(enrollment => new EnrollmentWithCourse(
                enrollment,
                enrollment.Course.Title,
                enrollment.Course.Description))
            .ToListAsync(cancellationToken);

        return (items, totalCount);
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

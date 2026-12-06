using EducationPlatform.Application.Enrollments.DTO;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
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
                enrollment.Course.Description,
                enrollment.Course.Status))
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<(IReadOnlyList<CourseRosterEntry> Items, int TotalCount)>
        GetRosterAsync(
            Guid courseId,
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default)
    {
        var query =
            from enrollment in dbContext.Enrollments.AsNoTracking()
            join student in dbContext.Users.AsNoTracking()
                on enrollment.StudentId equals student.Id
            where enrollment.CourseId == courseId
            select new { enrollment, student };

        var totalCount = await query.CountAsync(cancellationToken);

        // Active first, then by name; the ID keeps paging stable when names repeat.
        var items = await query
            .OrderBy(row => row.enrollment.Status)
            .ThenBy(row => row.student.DisplayName)
            .ThenBy(row => row.enrollment.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(row => new CourseRosterEntry(
                row.enrollment.StudentId,
                row.student.DisplayName,
                row.student.Email,
                row.enrollment.Status,
                row.enrollment.EnrolledAt,
                row.enrollment.WithdrawnAt,
                row.enrollment.RemovedBy != null,
                row.student.AvatarKey))
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<IReadOnlyList<Guid>> GetActiveStudentIdsAsync(
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Enrollments
            .AsNoTracking()
            .Where(enrollment =>
                enrollment.CourseId == courseId &&
                enrollment.Status == EnrollmentStatus.Active)
            .Select(enrollment => enrollment.StudentId)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> IsStudentLinkedToTeacherAsync(
        Guid studentId,
        Guid teacherId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Enrollments
            .AnyAsync(
                enrollment =>
                    enrollment.StudentId == studentId &&
                    enrollment.Course.TeacherId == teacherId,
                cancellationToken);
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

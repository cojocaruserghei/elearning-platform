using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.Infrastructure.Persistence.Repositories;

public sealed class CourseRepository(
        EducationPlatformDbContext dbContext
    ) : ICourseRepository
{
    public async Task AddAsync(Course course, CancellationToken cancellationToken = default)
    {
        await dbContext.Courses.AddAsync(course, cancellationToken);
    }

    public Task<Course?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return dbContext.Courses
            .SingleOrDefaultAsync(
                course => course.Id == id,
                cancellationToken);
    }

    public async Task<bool> HasContentAsync(Guid courseId, CancellationToken cancellationToken = default)
    {
        return await dbContext.CourseSessions.AnyAsync(
                   session => session.CourseId == courseId,
                   cancellationToken) ||
               await dbContext.Enrollments.AnyAsync(
                   enrollment => enrollment.CourseId == courseId,
                   cancellationToken) ||
               await dbContext.CourseMaterials.AnyAsync(
                   material => material.CourseId == courseId,
                   cancellationToken) ||
               await dbContext.CourseFaqItems.AnyAsync(
                   item => item.CourseId == courseId,
                   cancellationToken);
    }

    public void Remove(Course course)
    {
        dbContext.Courses.Remove(course);
    }

    public async Task<(IReadOnlyList<Course> Items, int TotalCount)> GetPageAsync(Guid? teacherId, Guid? visibleToStudentId, int pageNumber, int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Courses.AsNoTracking();

        if (teacherId.HasValue)
        {
            query = query.Where(course => course.TeacherId == teacherId.Value);
        }

        if (visibleToStudentId.HasValue)
        {
            var studentId = visibleToStudentId.Value;

            query = query.Where(course =>
                course.Status == CourseStatus.Published ||
                dbContext.Enrollments.Any(enrollment =>
                    enrollment.CourseId == course.Id &&
                    enrollment.StudentId == studentId &&
                    enrollment.Status == EnrollmentStatus.Active));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(course => course.CreatedAt)
            .ThenBy(course => course.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }
}

using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Models;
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

    public async Task<(IReadOnlyList<CourseListItem> Items, int TotalCount)> GetPageAsync(Guid? teacherId, Guid? visibleToStudentId,
        CourseListFilter filter, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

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

        // 016 research R6: the filter narrows the set the role allows, before paging.
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var pattern = "%" + LikePatterns.Escape(filter.Search.Trim()) + "%";

            query = query.Where(course =>
                EF.Functions.ILike(course.Title, pattern, LikePatterns.EscapeCharacter));
        }

        if (filter.Status.HasValue)
        {
            var status = filter.Status.Value;

            query = query.Where(course => course.Status == status);
        }

        if (filter.TeacherId.HasValue)
        {
            var filterTeacherId = filter.TeacherId.Value;

            query = query.Where(course => course.TeacherId == filterTeacherId);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        // The teacher's display name comes from a left join in the same query (016 FR-004).
        var rows = await (
                from course in query
                join teacher in dbContext.Users on course.TeacherId equals teacher.Id into teachers
                from teacher in teachers.DefaultIfEmpty()
                orderby course.CreatedAt descending, course.Id
                select new { Course = course, TeacherDisplayName = teacher == null ? null : teacher.DisplayName })
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var items = rows
            .Select(row => new CourseListItem(
                row.Course,
                string.IsNullOrWhiteSpace(row.TeacherDisplayName) ? null : row.TeacherDisplayName))
            .ToList();

        return (items, totalCount);
    }
}

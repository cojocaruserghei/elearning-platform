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
        // 020 research R1/R2: the title or the teacher's display name, ignoring letter case and accents.
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var pattern = TextSearch.Pattern(filter.Search);

            query = query.Where(course =>
                EF.Functions.ILike(
                    EF.Functions.Unaccent(course.Title),
                    EF.Functions.Unaccent(pattern),
                    LikePatterns.EscapeCharacter) ||
                dbContext.Users.Any(user =>
                    user.Id == course.TeacherId &&
                    EF.Functions.ILike(
                        EF.Functions.Unaccent(user.DisplayName),
                        EF.Functions.Unaccent(pattern),
                        LikePatterns.EscapeCharacter)));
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

        // 027 FR-017: a teacher who no longer exists counts as inactive.
        if (filter.InactiveTeacherOnly)
        {
            query = query.Where(course =>
                !dbContext.Users.Any(user => user.Id == course.TeacherId && user.IsActive));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        // The teacher's display name comes from a left join in the same query (016 FR-004).
        var joined =
            from course in query
            join teacher in dbContext.Users on course.TeacherId equals teacher.Id into teachers
            from teacher in teachers.DefaultIfEmpty()
            select new
            {
                Course = course,
                TeacherDisplayName = teacher == null ? null : teacher.DisplayName,
                TeacherIsActive = teacher != null && teacher.IsActive
            };

        // 020 research R4: the creation date, then the Id, so courses created at the same moment keep their
        // place on every page.
        var ordered = filter.Sort == CourseListSort.Oldest
            ? joined.OrderBy(row => row.Course.CreatedAt).ThenBy(row => row.Course.Id)
            : joined.OrderByDescending(row => row.Course.CreatedAt).ThenBy(row => row.Course.Id);

        var rows = await ordered
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var items = rows
            .Select(row => new CourseListItem(
                row.Course,
                string.IsNullOrWhiteSpace(row.TeacherDisplayName) ? null : row.TeacherDisplayName,
                row.TeacherIsActive))
            .ToList();

        return (items, totalCount);
    }

    public async Task<IReadOnlyList<PendingCoverUpload>> GetStalePendingCoverUploadsAsync(
        DateTimeOffset olderThan,
        int batchSize,
        CancellationToken cancellationToken = default)
    {
        // UpdatedAt is set when the upload starts, so a course changed later is only swept later.
        return await dbContext.Courses
            .AsNoTracking()
            .Where(course => course.PendingCoverUploadId != null && course.UpdatedAt <= olderThan)
            .OrderBy(course => course.UpdatedAt)
            .Take(batchSize)
            .Select(course => new PendingCoverUpload(course.Id, course.PendingCoverUploadId!.Value))
            .ToListAsync(cancellationToken);
    }

    public Task<CourseCoverState?> GetCoverStateAsync(Guid courseId, CancellationToken cancellationToken = default)
    {
        return dbContext.Courses
            .AsNoTracking()
            .Where(course => course.Id == courseId)
            .Select(course => new CourseCoverState(course.Status, course.CoverId))
            .SingleOrDefaultAsync(cancellationToken);
    }
}

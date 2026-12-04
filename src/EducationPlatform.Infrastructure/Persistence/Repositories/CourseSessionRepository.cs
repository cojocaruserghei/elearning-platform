using EducationPlatform.Application.CourseSessions.DTO;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.Infrastructure.Persistence.Repositories;

public sealed class CourseSessionRepository(
    EducationPlatformDbContext dbContext)
    : ICourseSessionRepository
{
    public async Task AddAsync(
        CourseSession session,
        CancellationToken cancellationToken = default)
    {
        await dbContext.CourseSessions.AddAsync(
            session,
            cancellationToken);
    }

    public async Task<IReadOnlyList<CourseSession>> GetByCourseAsync(
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.CourseSessions
            .AsNoTracking()
            .Where(session => session.CourseId == courseId)
            .OrderBy(session => session.StartsAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CourseSession>> GetByCourseForUpdateAsync(
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.CourseSessions
            .Where(session => session.CourseId == courseId)
            .ToListAsync(cancellationToken);
    }

    public async Task<CourseSession?> GetByIdAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        return await dbContext.CourseSessions
            .FirstOrDefaultAsync(
                session => session.Id == sessionId,
                cancellationToken);
    }

    public async Task<IReadOnlyList<CourseSessionWithCourse>> GetAllWithCoursesAsync(CancellationToken cancellationToken = default)
    {
        return await (
            from session in dbContext.CourseSessions.AsNoTracking()
            join course in dbContext.Courses.AsNoTracking()
                on session.CourseId equals course.Id
            orderby session.StartsAt
            select new CourseSessionWithCourse(
                session,
                course.Title)
        ).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CourseSessionWithCourse>> GetByTeacherWithCoursesAsync(Guid teacherId, CancellationToken cancellationToken = default)
    {
        return await (
            from session in dbContext.CourseSessions.AsNoTracking()
            join course in dbContext.Courses.AsNoTracking()
                on session.CourseId equals course.Id
            where course.TeacherId == teacherId
            orderby session.StartsAt
            select new CourseSessionWithCourse(
                session,
                course.Title)
        ).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CourseSessionWithCourse>> GetByStudentWithCoursesAsync(Guid studentId, CancellationToken cancellationToken = default)
    {
        return await (
            from session in dbContext.CourseSessions.AsNoTracking()
            join course in dbContext.Courses.AsNoTracking()
                on session.CourseId equals course.Id
            where dbContext.Enrollments.Any(enrollment =>
                enrollment.CourseId == session.CourseId &&
                enrollment.StudentId == studentId &&
                enrollment.Status == EnrollmentStatus.Active)
            orderby session.StartsAt
            select new CourseSessionWithCourse(
                session,
                course.Title)
        ).ToListAsync(cancellationToken);
    }
}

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

    public Task<bool> HasStartedSessionAsync(
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.CourseSessions.AnyAsync(
            session =>
                session.CourseId == courseId &&
                (session.Status == CourseSessionStatus.Live || session.Status == CourseSessionStatus.Completed),
            cancellationToken);
    }

    public async Task<bool> HasOverlappingSessionAsync(
        Guid teacherId,
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        Guid? excludedSessionId,
        CancellationToken cancellationToken = default)
    {
        return await (
            from session in dbContext.CourseSessions
            join course in dbContext.Courses
                on session.CourseId equals course.Id
            where course.TeacherId == teacherId
                && (session.Status == CourseSessionStatus.Scheduled || session.Status == CourseSessionStatus.Live)
                && session.Id != excludedSessionId
                && session.StartsAt < endsAt
                && startsAt < session.EndsAt
            select session.Id
        ).AnyAsync(cancellationToken);
    }

    public Task<IReadOnlyList<CourseSessionWithCourse>> GetAllWithCoursesAsync(
        CourseSessionRange range,
        CancellationToken cancellationToken = default) =>
        QueryWithCoursesAsync(range, sessions => sessions, cancellationToken);

    public Task<IReadOnlyList<CourseSessionWithCourse>> GetByTeacherWithCoursesAsync(
        Guid teacherId,
        CourseSessionRange range,
        CancellationToken cancellationToken = default) =>
        QueryWithCoursesAsync(
            range,
            sessions => sessions.Where(session => dbContext.Courses.Any(course =>
                course.Id == session.CourseId &&
                course.TeacherId == teacherId)),
            cancellationToken);

    public Task<IReadOnlyList<CourseSessionWithCourse>> GetByStudentWithCoursesAsync(
        Guid studentId,
        CourseSessionRange range,
        CancellationToken cancellationToken = default) =>
        QueryWithCoursesAsync(
            range,
            sessions => sessions.Where(session => dbContext.Enrollments.Any(enrollment =>
                enrollment.CourseId == session.CourseId &&
                enrollment.StudentId == studentId &&
                enrollment.Status == EnrollmentStatus.Active)),
            cancellationToken);

    private async Task<IReadOnlyList<CourseSessionWithCourse>> QueryWithCoursesAsync(
        CourseSessionRange range,
        Func<IQueryable<CourseSession>, IQueryable<CourseSession>> scope,
        CancellationToken cancellationToken)
    {
        var sessions = scope(dbContext.CourseSessions.AsNoTracking())
            .Where(session => session.StartsAt >= range.From && session.StartsAt < range.To);

        if (range.Status is { } status)
        {
            sessions = sessions.Where(session => session.Status == status);
        }

        return await (
            from session in sessions
            join course in dbContext.Courses.AsNoTracking()
                on session.CourseId equals course.Id
            join teacher in dbContext.Users.AsNoTracking()
                on course.TeacherId equals teacher.Id
            orderby session.StartsAt, session.Id
            select new CourseSessionWithCourse(
                session,
                course.Title,
                teacher.DisplayName,
                session.Status == CourseSessionStatus.Live
                    ? dbContext.LiveClassrooms
                        .Where(classroom =>
                            classroom.CourseSessionId == session.Id &&
                            classroom.Status == LiveClassroomStatus.Open)
                        .Select(classroom => (Guid?)classroom.Id)
                        .FirstOrDefault()
                    : null)
        ).ToListAsync(cancellationToken);
    }
}

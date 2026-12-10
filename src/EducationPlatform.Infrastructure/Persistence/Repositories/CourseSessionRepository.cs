using EducationPlatform.Application.Courses.Models;
using EducationPlatform.Application.CourseSessions.DTO;
using EducationPlatform.Application.CourseSessions.Models;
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

    public async Task<IReadOnlyList<SessionClassroomSummary>> GetClassroomSummariesAsync(
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        return await (
                from session in dbContext.CourseSessions
                join classroom in dbContext.LiveClassrooms on session.Id equals classroom.CourseSessionId
                where session.CourseId == courseId
                select new SessionClassroomSummary(
                    session.Id,
                    classroom.Id,
                    dbContext.ClassroomMessages.Any(message => message.ClassroomId == classroom.Id)))
            .AsNoTracking()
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

    public async Task<IReadOnlyList<TeacherClash>> GetTeacherClashesAsync(
        Guid courseId,
        Guid teacherId,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        var rows = await (
            from own in dbContext.CourseSessions
            where own.CourseId == courseId
                && own.Status == CourseSessionStatus.Scheduled
                && own.EndsAt > now
            from other in dbContext.CourseSessions
            join otherCourse in dbContext.Courses
                on other.CourseId equals otherCourse.Id
            where otherCourse.TeacherId == teacherId
                && otherCourse.Id != courseId
                && (other.Status == CourseSessionStatus.Scheduled || other.Status == CourseSessionStatus.Live)
                && other.StartsAt < own.EndsAt
                && own.StartsAt < other.EndsAt
            orderby own.StartsAt, own.Id, other.StartsAt, other.Id
            select new
            {
                OwnId = own.Id,
                OwnTitle = own.Title,
                OwnStartsAt = own.StartsAt,
                OwnEndsAt = own.EndsAt,
                OtherId = other.Id,
                OtherTitle = other.Title,
                OtherStartsAt = other.StartsAt,
                OtherEndsAt = other.EndsAt,
                OtherStatus = other.Status,
                OtherCourseId = otherCourse.Id,
                OtherCourseTitle = otherCourse.Title
            }
        ).AsNoTracking().ToListAsync(cancellationToken);

        return rows
            .Select(row => new TeacherClash(
                new ClashSession(row.OwnId, row.OwnTitle, row.OwnStartsAt, row.OwnEndsAt),
                new ClashSession(row.OtherId, row.OtherTitle, row.OtherStartsAt, row.OtherEndsAt),
                row.OtherStatus,
                row.OtherCourseId,
                row.OtherCourseTitle))
            .ToList();
    }

    public Task<IReadOnlyList<CourseSessionWithCourse>> GetAllWithCoursesAsync(
        CourseSessionRange range,
        CancellationToken cancellationToken = default) =>
        QueryWithCoursesAsync(range, sessions => sessions, cancellationToken);

    public Task<IReadOnlyList<CourseSessionWithCourse>> GetForUserWithCoursesAsync(
        Guid userId,
        bool includeTaught,
        bool includeEnrolled,
        CourseSessionRange range,
        CancellationToken cancellationToken = default) =>
        QueryWithCoursesAsync(
            range,
            // One WHERE with OR, so a session the user both teaches and attends comes back once.
            sessions => sessions.Where(session =>
                (includeTaught && dbContext.Courses.Any(course =>
                    course.Id == session.CourseId &&
                    course.TeacherId == userId)) ||
                (includeEnrolled && dbContext.Enrollments.Any(enrollment =>
                    enrollment.CourseId == session.CourseId &&
                    enrollment.StudentId == userId &&
                    enrollment.Status == EnrollmentStatus.Active))),
            cancellationToken);

    public async Task<(IReadOnlyList<LiveCourseSession> Items, int TotalCount)> GetLivePageAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        // A Live session with its Open classroom; the teacher joins left so a missing name never hides it.
        var live =
            from session in dbContext.CourseSessions.AsNoTracking()
            where session.Status == CourseSessionStatus.Live
            join classroom in dbContext.LiveClassrooms.AsNoTracking()
                on session.Id equals classroom.CourseSessionId
            where classroom.Status == LiveClassroomStatus.Open
            join course in dbContext.Courses.AsNoTracking()
                on session.CourseId equals course.Id
            join teacher in dbContext.Users.AsNoTracking()
                on course.TeacherId equals teacher.Id into teachers
            from teacher in teachers.DefaultIfEmpty()
            select new
            {
                SessionId = session.Id,
                session.CourseId,
                CourseTitle = course.Title,
                SessionTitle = session.Title,
                course.TeacherId,
                TeacherDisplayName = teacher == null ? null : teacher.DisplayName,
                ScheduledStartsAt = session.StartsAt,
                ScheduledEndsAt = session.EndsAt,
                StartedAt = classroom.CreatedAt,
                LiveClassroomId = classroom.Id,
            };

        var totalCount = await live.CountAsync(cancellationToken);

        var rows = await live
            .OrderBy(row => row.StartedAt)
            .ThenBy(row => row.SessionId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var items = rows
            .Select(row => new LiveCourseSession(
                row.SessionId,
                row.CourseId,
                row.CourseTitle,
                row.SessionTitle,
                row.TeacherId,
                string.IsNullOrWhiteSpace(row.TeacherDisplayName) ? null : row.TeacherDisplayName,
                row.ScheduledStartsAt,
                row.ScheduledEndsAt,
                row.StartedAt,
                row.LiveClassroomId))
            .ToList();

        return (items, totalCount);
    }

    public async Task<(IReadOnlyList<LiveNowSession> Live, IReadOnlyList<LiveNowSession> Upcoming)> GetLiveNowForUserAsync(
        Guid userId,
        bool includeTaught,
        bool includeEnrolled,
        DateTimeOffset now,
        DateTimeOffset until,
        CancellationToken cancellationToken = default)
    {
        // The same OR as GetForUserWithCoursesAsync, so a session the user both teaches and attends comes back once.
        var mine = dbContext.CourseSessions.AsNoTracking()
            .Where(session =>
                (includeTaught && dbContext.Courses.Any(course =>
                    course.Id == session.CourseId &&
                    course.TeacherId == userId)) ||
                (includeEnrolled && dbContext.Enrollments.Any(enrollment =>
                    enrollment.CourseId == session.CourseId &&
                    enrollment.StudentId == userId &&
                    enrollment.Status == EnrollmentStatus.Active)));

        // Live: an Open classroom; it went live when the classroom was created (016 research R2).
        var liveRows = await (
            from session in mine
            where session.Status == CourseSessionStatus.Live
            join classroom in dbContext.LiveClassrooms.AsNoTracking()
                on session.Id equals classroom.CourseSessionId
            where classroom.Status == LiveClassroomStatus.Open
            join course in dbContext.Courses.AsNoTracking()
                on session.CourseId equals course.Id
            orderby classroom.CreatedAt, session.Id
            select new LiveNowSession(
                session.Id,
                session.CourseId,
                course.Title,
                session.Title,
                session.StartsAt,
                session.EndsAt,
                session.Status,
                classroom.CreatedAt,
                classroom.Id,
                course.TeacherId == userId)
        ).ToListAsync(cancellationToken);

        var upcomingRows = await (
            from session in mine
            where session.Status == CourseSessionStatus.Scheduled
                && session.EndsAt > now
                && session.StartsAt < until
            join course in dbContext.Courses.AsNoTracking()
                on session.CourseId equals course.Id
            orderby session.StartsAt, session.Id
            select new LiveNowSession(
                session.Id,
                session.CourseId,
                course.Title,
                session.Title,
                session.StartsAt,
                session.EndsAt,
                session.Status,
                null,
                null,
                course.TeacherId == userId)
        ).ToListAsync(cancellationToken);

        return (liveRows, upcomingRows);
    }

    private async Task<IReadOnlyList<CourseSessionWithCourse>> QueryWithCoursesAsync(
        CourseSessionRange range,
        Func<IQueryable<CourseSession>, IQueryable<CourseSession>> scope,
        CancellationToken cancellationToken)
    {
        var sessions = scope(dbContext.CourseSessions.AsNoTracking())
            .Where(session => session.StartsAt >= range.From && session.StartsAt < range.To);

        if (range.Statuses.Count > 0)
        {
            var statuses = range.Statuses.ToList();
            sessions = sessions.Where(session => statuses.Contains(session.Status));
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
                course.TeacherId,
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

using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Application.Notifications.Payloads;
using EducationPlatform.Domain.Enums;
using EducationPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.Infrastructure.Notifications;

/// <summary>
/// The digest's sessions per user (research R6): two read-only queries, one for teachers and one for
/// Active students, both limited to active users. Grouped in memory: a day's sessions are few.
/// </summary>
public sealed class DailyDigestQuery(EducationPlatformDbContext dbContext) : IDailyDigestQuery
{
    private static readonly CourseSessionStatus[] DigestStatuses = [CourseSessionStatus.Scheduled, CourseSessionStatus.Live];

    public async Task<IReadOnlyList<DigestEntry>> GetDigestAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken = default)
    {
        // "from" is a query keyword, so the bounds get their own names.
        var windowStart = from;
        var windowEnd = to;

        var sessions =
            from session in dbContext.CourseSessions.AsNoTracking()
            join course in dbContext.Courses.AsNoTracking() on session.CourseId equals course.Id
            where session.StartsAt >= windowStart && session.StartsAt < windowEnd &&
                  DigestStatuses.Contains(session.Status) &&
                  course.Status != CourseStatus.Archived
            select new { session, course };

        var teaching = await (
                from row in sessions
                join user in dbContext.Users.AsNoTracking() on row.course.TeacherId equals user.Id
                where user.IsActive
                select new DigestRow(
                    user.Id,
                    row.course.Id,
                    row.course.Title,
                    row.session.Id,
                    row.session.Title,
                    row.session.StartsAt,
                    row.session.EndsAt))
            .ToListAsync(cancellationToken);

        var attending = await (
                from row in sessions
                join enrollment in dbContext.Enrollments.AsNoTracking() on row.course.Id equals enrollment.CourseId
                join user in dbContext.Users.AsNoTracking() on enrollment.StudentId equals user.Id
                where enrollment.Status == EnrollmentStatus.Active && user.IsActive
                select new DigestRow(
                    user.Id,
                    row.course.Id,
                    row.course.Title,
                    row.session.Id,
                    row.session.Title,
                    row.session.StartsAt,
                    row.session.EndsAt))
            .ToListAsync(cancellationToken);

        var teachingByUser = teaching.ToLookup(row => row.UserId);
        var attendingByUser = attending.ToLookup(row => row.UserId);

        return teaching.Select(row => row.UserId)
            .Concat(attending.Select(row => row.UserId))
            .Distinct()
            .Order()
            .Select(userId => new DigestEntry(
                userId,
                Items(teachingByUser[userId]),
                Items(attendingByUser[userId])))
            .ToList();
    }

    private static List<DigestSessionItem> Items(IEnumerable<DigestRow> rows) =>
        rows.OrderBy(row => row.StartsAt)
            .ThenBy(row => row.SessionId)
            .Select(row => new DigestSessionItem(
                row.CourseId,
                row.CourseTitle,
                row.SessionId,
                row.SessionTitle,
                row.StartsAt,
                row.EndsAt))
            .ToList();

    private sealed record DigestRow(
        Guid UserId,
        Guid CourseId,
        string CourseTitle,
        Guid SessionId,
        string SessionTitle,
        DateTimeOffset StartsAt,
        DateTimeOffset EndsAt);
}

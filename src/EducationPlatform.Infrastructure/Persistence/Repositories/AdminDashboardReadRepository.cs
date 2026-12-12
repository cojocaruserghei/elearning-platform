using EducationPlatform.Application.AdminDashboard.Interfaces;
using EducationPlatform.Application.AdminDashboard.Models;
using EducationPlatform.Application.Identity;
using EducationPlatform.Domain.Enums;
using EducationPlatform.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.Infrastructure.Persistence.Repositories;

/// <summary>The Admin dashboard's figures (028 research R2, R3), counted by PostgreSQL.</summary>
public sealed class AdminDashboardReadRepository(
    EducationPlatformDbContext dbContext)
    : IAdminDashboardReadRepository
{
    public async Task<DashboardCounts> GetCountsAsync(CancellationToken cancellationToken = default)
    {
        var courses = await dbContext.Courses
            .GroupBy(course => course.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.Status, row => row.Count, cancellationToken);

        var activeStudents = Students().Where(user => user.IsActive);
        var activeStudentCount = await activeStudents.CountAsync(cancellationToken);
        var enrolledStudentCount = await activeStudents.CountAsync(
            user => dbContext.Enrollments.Any(enrollment =>
                enrollment.StudentId == user.Id &&
                enrollment.Status == EnrollmentStatus.Active),
            cancellationToken);

        // No rows means no group, so the totals are null.
        var recordings = await dbContext.SessionRecordings
            .Where(recording => recording.Status == RecordingStatus.Ready)
            .GroupBy(_ => 1)
            .Select(group => new
            {
                Count = group.Count(),
                Seconds = group.Sum(recording => (long)(recording.DurationSeconds ?? 0))
            })
            .SingleOrDefaultAsync(cancellationToken);

        // FR-006: files still being scanned count, infected ones don't (012 FR-004).
        var documents = await dbContext.CourseMaterials
            .Where(material => material.ScanStatus != ScanStatus.Infected)
            .GroupBy(_ => 1)
            .Select(group => new
            {
                Count = group.Count(),
                Bytes = group.Sum(material => material.SizeBytes)
            })
            .SingleOrDefaultAsync(cancellationToken);

        return new DashboardCounts(
            courses.GetValueOrDefault(CourseStatus.Draft),
            courses.GetValueOrDefault(CourseStatus.Published),
            courses.GetValueOrDefault(CourseStatus.Archived),
            activeStudentCount,
            enrolledStudentCount,
            recordings?.Count ?? 0,
            recordings?.Seconds ?? 0,
            documents?.Count ?? 0,
            documents?.Bytes ?? 0);
    }

    public async Task<IReadOnlyList<int>> GetActiveEnrollmentCountsAsync(
        CancellationToken cancellationToken = default) =>
        await CourseEnrollments()
            .Select(row => row.EnrolledStudents)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TopCourseRow>> GetTopCoursesAsync(
        int count,
        CancellationToken cancellationToken = default) =>
        await CourseEnrollments()
            .Where(row => row.EnrolledStudents > 0)
            .OrderByDescending(row => row.EnrolledStudents)
            .ThenBy(row => row.Title)
            .ThenBy(row => row.CourseId)
            .Take(count)
            .Select(row => new TopCourseRow(
                row.CourseId,
                row.Title,
                row.Status,
                dbContext.Users
                    .Where(user => user.Id == row.TeacherId)
                    .Select(user => user.DisplayName)
                    .First(),
                row.EnrolledStudents))
            .ToListAsync(cancellationToken);

    public async Task<TrendCounts> GetTrendCountsAsync(
        IReadOnlyList<DateTimeOffset> periodStarts,
        CancellationToken cancellationToken = default)
    {
        if (periodStarts.Count == 0)
        {
            throw new ArgumentException("At least one period is required.", nameof(periodStarts));
        }

        // width_bucket gives the 1-based position of the last start at or before the time.
        var starts = periodStarts.Select(start => start.UtcDateTime).ToArray();
        var first = starts[0];
        var studentRole = IdentityRules.StudentRole.ToUpperInvariant();

        var enrollments = await dbContext.Database
            .SqlQuery<PeriodRow>(
                $"""
                SELECT width_bucket("EnrolledAt", {starts}) - 1 AS "Index", count(*)::int AS "Count"
                FROM "Enrollments"
                WHERE "EnrolledAt" >= {first}
                GROUP BY 1
                """)
            .ToDictionaryAsync(row => row.Index, row => row.Count, cancellationToken);

        var registrations = await dbContext.Database
            .SqlQuery<PeriodRow>(
                $"""
                SELECT width_bucket(u."CreatedAt", {starts}) - 1 AS "Index", count(*)::int AS "Count"
                FROM "AspNetUsers" u
                WHERE u."CreatedAt" >= {first}
                  AND EXISTS (
                      SELECT 1
                      FROM "AspNetUserRoles" ur
                      JOIN "AspNetRoles" r ON r."Id" = ur."RoleId"
                      WHERE ur."UserId" = u."Id" AND r."NormalizedName" = {studentRole})
                GROUP BY 1
                """)
            .ToDictionaryAsync(row => row.Index, row => row.Count, cancellationToken);

        return new TrendCounts(enrollments, registrations);
    }

    private IQueryable<ApplicationUser> Students()
    {
        var studentRole = IdentityRules.StudentRole.ToUpperInvariant();

        return dbContext.Users.Where(user => dbContext.UserRoles.Any(userRole =>
            userRole.UserId == user.Id &&
            dbContext.Roles.Any(role =>
                role.Id == userRole.RoleId &&
                role.NormalizedName == studentRole)));
    }

    /// <summary>Published and Archived courses with their Active enrollments, 0 included.</summary>
    private IQueryable<CourseEnrollmentRow> CourseEnrollments() =>
        dbContext.Courses
            .Where(course => course.Status == CourseStatus.Published || course.Status == CourseStatus.Archived)
            .Select(course => new CourseEnrollmentRow
            {
                CourseId = course.Id,
                Title = course.Title,
                Status = course.Status,
                TeacherId = course.TeacherId,
                EnrolledStudents = dbContext.Enrollments.Count(enrollment =>
                    enrollment.CourseId == course.Id &&
                    enrollment.Status == EnrollmentStatus.Active)
            });

    private sealed class CourseEnrollmentRow
    {
        public Guid CourseId { get; init; }

        public string Title { get; init; } = string.Empty;

        public CourseStatus Status { get; init; }

        public Guid TeacherId { get; init; }

        public int EnrolledStudents { get; init; }
    }

    private sealed class PeriodRow
    {
        public int Index { get; init; }

        public int Count { get; init; }
    }
}

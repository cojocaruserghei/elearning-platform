using EducationPlatform.Application.Catalog.DTO;
using EducationPlatform.Application.Catalog.Interfaces;
using EducationPlatform.Application.Catalog.Models;
using EducationPlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.Infrastructure.Persistence.Repositories;

/// <summary>
/// The public catalog read model (006). Each call is one projection over Published courses: the teacher's
/// display name comes from a join, and the next session and the upcoming count come from correlated
/// subqueries, so nothing private is ever loaded (research R2).
/// </summary>
public sealed class CatalogReadRepository(
    EducationPlatformDbContext dbContext)
    : ICatalogReadRepository
{
    public async Task<(IReadOnlyList<CatalogCourseRow> Items, int TotalCount)> GetPageAsync(
        DateTimeOffset now,
        CatalogListFilter filter,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        var rows = PublishedCourses(now);

        // 020 research R1/R2: the title or the teacher's display name, ignoring letter case and accents,
        // within the Published courses and before counting.
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var pattern = TextSearch.Pattern(filter.Search);

            rows = rows.Where(row =>
                EF.Functions.ILike(
                    EF.Functions.Unaccent(row.Title),
                    EF.Functions.Unaccent(pattern),
                    LikePatterns.EscapeCharacter) ||
                EF.Functions.ILike(
                    EF.Functions.Unaccent(row.TeacherDisplayName),
                    EF.Functions.Unaccent(pattern),
                    LikePatterns.EscapeCharacter));
        }

        var totalCount = await rows.CountAsync(cancellationToken);

        var ordered = filter.Sort switch
        {
            // 020 research R4: the creation date, then the ID so pages stay stable.
            CatalogSort.Newest => rows.OrderByDescending(row => row.CreatedAt).ThenBy(row => row.Id),
            CatalogSort.Oldest => rows.OrderBy(row => row.CreatedAt).ThenBy(row => row.Id),

            // FR-004: soonest first, undated courses last, then title, then ID so pages stay stable.
            _ => rows
                .OrderBy(row => row.NextSessionStartsAt == null)
                .ThenBy(row => row.NextSessionStartsAt)
                .ThenBy(row => row.Title)
                .ThenBy(row => row.Id)
        };

        var items = await ordered
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(row => new CatalogCourseRow(
                row.Id,
                row.Title,
                row.Description,
                row.TeacherDisplayName,
                row.NextSessionStartsAt,
                row.UpcomingSessionCount,
                row.CoverId))
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<CatalogCourseDetails?> GetPublishedCourseAsync(
        Guid courseId,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        var course = await PublishedCourses(now)
            .SingleOrDefaultAsync(row => row.Id == courseId, cancellationToken);

        if (course is null)
        {
            return null;
        }

        // FR-005: Scheduled and Live sessions only, without descriptions or reasons.
        var sessions = await dbContext.CourseSessions
            .AsNoTracking()
            .Where(session =>
                session.CourseId == courseId &&
                (session.Status == CourseSessionStatus.Scheduled ||
                 session.Status == CourseSessionStatus.Live))
            .OrderBy(session => session.StartsAt)
            .ThenBy(session => session.Id)
            .Select(session => new CatalogSession(
                session.Id,
                session.Title,
                session.StartsAt,
                session.EndsAt,
                session.Status))
            .ToListAsync(cancellationToken);

        return new CatalogCourseDetails(
            course.Id,
            course.Title,
            course.Description,
            course.TeacherDisplayName,
            course.NextSessionStartsAt,
            sessions,
            course.CoverId);
    }

    private IQueryable<PublishedCourseRow> PublishedCourses(DateTimeOffset now) =>
        from course in dbContext.Courses.AsNoTracking()
        where course.Status == CourseStatus.Published
        join teacher in dbContext.Users on course.TeacherId equals teacher.Id
        select new PublishedCourseRow
        {
            Id = course.Id,
            Title = course.Title,
            Description = course.Description,
            CoverId = course.CoverId,
            CreatedAt = course.CreatedAt,
            TeacherDisplayName = teacher.DisplayName,
            NextSessionStartsAt = dbContext.CourseSessions
                .Where(session =>
                    session.CourseId == course.Id &&
                    session.Status == CourseSessionStatus.Scheduled &&
                    session.StartsAt > now)
                .Min(session => (DateTimeOffset?)session.StartsAt),
            UpcomingSessionCount = dbContext.CourseSessions
                .Count(session =>
                    session.CourseId == course.Id &&
                    session.Status == CourseSessionStatus.Scheduled &&
                    session.StartsAt > now)
        };

    /// <summary>
    /// A member-init projection, so EF Core can still sort and filter on it. A constructor-built record
    /// would not translate.
    /// </summary>
    private sealed class PublishedCourseRow
    {
        public Guid Id { get; init; }

        public string Title { get; init; } = string.Empty;

        public string? Description { get; init; }

        public Guid? CoverId { get; init; }

        public DateTimeOffset CreatedAt { get; init; }

        public string TeacherDisplayName { get; init; } = string.Empty;

        public DateTimeOffset? NextSessionStartsAt { get; init; }

        public int UpcomingSessionCount { get; init; }
    }
}

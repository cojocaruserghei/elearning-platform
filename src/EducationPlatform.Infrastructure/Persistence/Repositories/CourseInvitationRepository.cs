using EducationPlatform.Application.CourseInvitations.DTO;
using EducationPlatform.Application.CourseInvitations.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.Infrastructure.Persistence.Repositories;

public sealed class CourseInvitationRepository(
    EducationPlatformDbContext dbContext)
    : ICourseInvitationRepository
{
    public void Add(CourseInvitation invitation) =>
        dbContext.CourseInvitations.Add(invitation);

    public Task<InvitationWithCourse?> GetByTokenHashAsync(
        string tokenHash,
        CancellationToken cancellationToken = default) =>
        WithCourse(dbContext.CourseInvitations.Where(invitation => invitation.TokenHash == tokenHash))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<InvitationWithCourse?> GetByIdAsync(
        Guid invitationId,
        CancellationToken cancellationToken = default) =>
        WithCourse(dbContext.CourseInvitations.Where(invitation => invitation.Id == invitationId))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<CourseInvitation>> GetPendingByCourseForUpdateAsync(
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.CourseInvitations
            .Where(invitation =>
                invitation.CourseId == courseId &&
                invitation.Status == InvitationStatus.Pending)
            .ToListAsync(cancellationToken);
    }

    public Task<int> CountCreatedSinceAsync(
        Guid courseId,
        DateTimeOffset since,
        CancellationToken cancellationToken = default)
    {
        return dbContext.CourseInvitations
            .CountAsync(
                invitation => invitation.CourseId == courseId && invitation.CreatedAt >= since,
                cancellationToken);
    }

    public async Task<IReadOnlyList<CourseInvitation>> GetForTargetsAsync(
        Guid courseId,
        IReadOnlyCollection<Guid> studentIds,
        IReadOnlyCollection<string> emails,
        CancellationToken cancellationToken = default)
    {
        if (studentIds.Count == 0 && emails.Count == 0)
        {
            return [];
        }

        var ids = studentIds.Distinct().ToArray();
        var addresses = emails.Distinct().ToArray();

        return await dbContext.CourseInvitations
            .AsNoTracking()
            .Where(invitation =>
                invitation.CourseId == courseId &&
                ((invitation.StudentId != null && ids.Contains(invitation.StudentId.Value)) ||
                 (invitation.Email != null && addresses.Contains(invitation.Email))))
            .ToListAsync(cancellationToken);
    }

    public Task<CourseInvitation?> FindPendingForUserAsync(
        Guid courseId,
        Guid userId,
        string? normalizedEmail,
        CancellationToken cancellationToken = default)
    {
        return dbContext.CourseInvitations
            .Where(invitation =>
                invitation.CourseId == courseId &&
                invitation.Status == InvitationStatus.Pending &&
                (invitation.StudentId == userId ||
                 (normalizedEmail != null && invitation.Email == normalizedEmail)))
            .OrderBy(invitation => invitation.CreatedAt)
            .ThenBy(invitation => invitation.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<CourseInvitation> Items, int TotalCount)> ListByCourseAsync(
        Guid courseId,
        IReadOnlyCollection<InvitationStatus>? storedStatuses,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.CourseInvitations
            .AsNoTracking()
            .Where(invitation => invitation.CourseId == courseId);

        if (storedStatuses is not null)
        {
            if (storedStatuses.Count == 0)
            {
                return ([], 0);
            }

            var statuses = storedStatuses.ToArray();
            query = query.Where(invitation => statuses.Contains(invitation.Status));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(invitation => invitation.CreatedAt)
            .ThenBy(invitation => invitation.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<IReadOnlyList<InvitationWithCourse>> ListPendingForUserAsync(
        Guid userId,
        string? normalizedEmail,
        int max,
        CancellationToken cancellationToken = default)
    {
        var pending = dbContext.CourseInvitations
            .AsNoTracking()
            .Where(invitation =>
                invitation.Status == InvitationStatus.Pending &&
                (invitation.StudentId == userId ||
                 (normalizedEmail != null && invitation.Email == normalizedEmail)))
            // Order before the projection: EF can't translate an ordering on the record it builds.
            .OrderByDescending(invitation => invitation.CreatedAt)
            .ThenBy(invitation => invitation.Id)
            .Take(max);

        var rows = await WithCourse(pending).ToListAsync(cancellationToken);

        // The join doesn't keep the order, so sort the page again in memory.
        return rows
            .OrderByDescending(row => row.Invitation.CreatedAt)
            .ThenBy(row => row.Invitation.Id)
            .ToList();
    }

    private IQueryable<InvitationWithCourse> WithCourse(IQueryable<CourseInvitation> invitations) =>
        from invitation in invitations
        join course in dbContext.Courses on invitation.CourseId equals course.Id
        select new InvitationWithCourse(
            invitation,
            course.Title,
            course.Status,
            dbContext.CourseSessions.Any(session =>
                session.CourseId == course.Id &&
                (session.Status == CourseSessionStatus.Live || session.Status == CourseSessionStatus.Completed)));
}

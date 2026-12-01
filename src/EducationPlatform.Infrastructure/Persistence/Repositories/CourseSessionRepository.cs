using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Domain.Entities;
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

    public async Task<CourseSession?> GetByIdAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        return await dbContext.CourseSessions
            .FirstOrDefaultAsync(
                session => session.Id == sessionId,
                cancellationToken);
    }
}

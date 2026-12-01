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
}

using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.Infrastructure.Persistence.Repositories;

public sealed class LiveClassroomRepository(
    EducationPlatformDbContext dbContext)
    : ILiveClassroomRepository
{
    public async Task<LiveClassroom?> GetByCourseSessionIdAsync(
        Guid courseSessionId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.LiveClassrooms
            .FirstOrDefaultAsync(
                classroom => classroom.CourseSessionId == courseSessionId,
                cancellationToken);
    }

    public async Task AddAsync(
        LiveClassroom classroom,
        CancellationToken cancellationToken = default)
    {
        await dbContext.LiveClassrooms.AddAsync(
            classroom,
            cancellationToken);
    }

    public async Task<LiveClassroom?> GetByIdAsync(
        Guid classroomId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.LiveClassrooms
            .FirstOrDefaultAsync(
                classroom => classroom.Id == classroomId,
                cancellationToken);
    }
}

using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.Infrastructure.Persistence.Repositories;

public sealed class CourseTeacherChangeRepository(EducationPlatformDbContext dbContext)
    : ICourseTeacherChangeRepository
{
    public async Task AddAsync(CourseTeacherChange change, CancellationToken cancellationToken = default) =>
        await dbContext.CourseTeacherChanges.AddAsync(change, cancellationToken);

    public async Task<IReadOnlyList<CourseTeacherChange>> ListByCourseAsync(
        Guid courseId,
        CancellationToken cancellationToken = default) =>
        await dbContext.CourseTeacherChanges
            .AsNoTracking()
            .Where(change => change.CourseId == courseId)
            .OrderByDescending(change => change.ChangedAt)
            .ThenBy(change => change.Id)
            .ToListAsync(cancellationToken);
}

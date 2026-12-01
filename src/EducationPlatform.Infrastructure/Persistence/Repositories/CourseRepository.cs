using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.Infrastructure.Persistence.Repositories;

public class CourseRepository(
        EducationPlatformDbContext dbContext
    ) : ICourseRepository
{
    public async Task AddAsync(Course course, CancellationToken cancellationToken = default)
    {
        await dbContext.Courses.AddAsync(course, cancellationToken);
    }

    public Task<Course?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return dbContext.Courses
            .SingleOrDefaultAsync(
                course => course.Id == id,
                cancellationToken);
    }

    public async Task<(IReadOnlyList<Course> Items, int TotalCount)> GetPageAsync(Guid? teacherId, CourseStatus? status, int pageNumber, int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Courses.AsNoTracking();

        if (teacherId.HasValue)
        {
            query = query.Where(course => course.TeacherId == teacherId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(course => course.Status == status.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(course => course.CreatedAt)
            .ThenBy(course => course.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }
}

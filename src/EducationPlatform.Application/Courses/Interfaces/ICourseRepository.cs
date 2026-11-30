using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Courses.Interfaces;

public interface ICourseRepository
{
    Task AddAsync(
        Course course,
        CancellationToken cancellationToken = default);

    Task<Course?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}

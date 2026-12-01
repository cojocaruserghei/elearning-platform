using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Courses.Interfaces;

public interface ICourseRepository
{
    Task AddAsync(
        Course course,
        CancellationToken cancellationToken = default);

    Task<Course?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<Course> Items, int TotalCount)> GetPageAsync(
        Guid? teacherId,
        CourseStatus? status,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);
}

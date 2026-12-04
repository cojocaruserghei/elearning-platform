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

    /// <summary>
    /// True when the course has any session or enrollment (FR-014a). Materials join this check once
    /// 012 exists.
    /// </summary>
    Task<bool> HasContentAsync(
        Guid courseId,
        CancellationToken cancellationToken = default);

    void Remove(Course course);

    Task<(IReadOnlyList<Course> Items, int TotalCount)> GetPageAsync(
        Guid? teacherId,
        CourseStatus? status,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);
}

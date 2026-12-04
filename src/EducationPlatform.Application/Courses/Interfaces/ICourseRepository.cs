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

    /// <summary>
    /// True when the course has any session or enrollment (FR-014a). Materials join this check once
    /// 012 exists.
    /// </summary>
    Task<bool> HasContentAsync(
        Guid courseId,
        CancellationToken cancellationToken = default);

    void Remove(Course course);

    /// <summary>
    /// One page of courses, newest first. <paramref name="teacherId"/> keeps only that teacher's courses.
    /// <paramref name="visibleToStudentId"/> keeps Published courses plus any course in which that student
    /// has an Active enrollment (FR-009).
    /// </summary>
    Task<(IReadOnlyList<Course> Items, int TotalCount)> GetPageAsync(
        Guid? teacherId,
        Guid? visibleToStudentId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);
}

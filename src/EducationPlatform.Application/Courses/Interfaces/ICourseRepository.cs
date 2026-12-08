using EducationPlatform.Application.Courses.Models;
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
    /// True when the course has any session, enrollment, material or FAQ entry (FR-014a, 012 FR-009).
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
    Task<(IReadOnlyList<CourseListItem> Items, int TotalCount)> GetPageAsync(
        Guid? teacherId,
        Guid? visibleToStudentId,
        CourseListFilter filter,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Cover uploads still Scanning whose course was last changed at or before <paramref name="olderThan"/>,
    /// at most <paramref name="batchSize"/> (019 research R1).
    /// </summary>
    Task<IReadOnlyList<PendingCoverUpload>> GetStalePendingCoverUploadsAsync(
        DateTimeOffset olderThan,
        int batchSize,
        CancellationToken cancellationToken = default);

    /// <summary>The course's status and current cover, untracked; null when it doesn't exist (019 research R5).</summary>
    Task<CourseCoverState?> GetCoverStateAsync(
        Guid courseId,
        CancellationToken cancellationToken = default);
}

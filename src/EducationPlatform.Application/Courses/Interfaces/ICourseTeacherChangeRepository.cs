using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Courses.Interfaces;

/// <summary>The history of a course's teacher changes (027 data-model.md).</summary>
public interface ICourseTeacherChangeRepository
{
    Task AddAsync(CourseTeacherChange change, CancellationToken cancellationToken = default);

    /// <summary>Untracked, newest first.</summary>
    Task<IReadOnlyList<CourseTeacherChange>> ListByCourseAsync(
        Guid courseId,
        CancellationToken cancellationToken = default);
}

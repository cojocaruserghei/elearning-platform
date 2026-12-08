using EducationPlatform.Application.Enrollments.DTO;
using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Enrollments.Interfaces;

public interface IEnrollmentRepository
{
    Task<Enrollment?> GetByCourseAndStudentAsync(
        Guid courseId,
        Guid studentId,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<EnrollmentWithCourse> Items, int TotalCount)>
        GetByStudentAsync(
            Guid studentId,
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default);

    /// <summary>A course's enrollments in every status, with each student's Identity details (FR-009c).</summary>
    Task<(IReadOnlyList<CourseRosterEntry> Items, int TotalCount)>
        GetRosterAsync(
            Guid courseId,
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default);

    /// <summary>Whether the student is or was enrolled in any course the teacher teaches (FR-009d).</summary>
    Task<bool> IsStudentLinkedToTeacherAsync(
        Guid studentId,
        Guid teacherId,
        CancellationToken cancellationToken = default);

    /// <summary>The students with an Active enrollment in the course (011 US3).</summary>
    Task<IReadOnlyList<Guid>> GetActiveStudentIdsAsync(
        Guid courseId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 018 US4: one page of distinct students who are or were enrolled in the teacher's courses, with
    /// their enrollments in those courses, plus the teacher's courses that have any enrollment.
    /// </summary>
    Task<(IReadOnlyList<TeacherStudent> Items, int TotalCount, IReadOnlyList<TeacherCourseOption> CourseOptions)>
        GetTeacherStudentsPageAsync(
            Guid teacherId,
            TeacherStudentFilter filter,
            CancellationToken cancellationToken = default);

    Task AddAsync(
        Enrollment enrollment,
        CancellationToken cancellationToken = default);
}

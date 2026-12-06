using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Courses.Services;

public enum CourseContentAccessError
{
    /// <summary>The course is missing or the caller can't read it. Hides its existence (404).</summary>
    NotFound,

    /// <summary>The caller can read the course but not change its content (403).</summary>
    Forbidden,

    /// <summary>The course is Archived, so its content is read-only (409).</summary>
    CourseArchived
}

/// <summary><paramref name="IsStaff"/>: Admin or the course's teacher.</summary>
public sealed record CourseContentAccessResult(Course? Course, bool IsStaff, CourseContentAccessError? Error)
{
    public bool Succeeded => Course is not null;

    public static CourseContentAccessResult Allowed(Course course, bool isStaff) => new(course, isStaff, null);

    public static CourseContentAccessResult Denied(CourseContentAccessError error) => new(null, false, error);
}

/// <summary>
/// Who can read and change a course's materials and FAQ (spec 012 FR-006, research R8). Staff are Admins
/// and the course's teacher; readers are staff and students with an Active enrollment.
/// </summary>
public sealed class CourseContentAccess(
    ICurrentUser currentUser,
    ICourseRepository courseRepository,
    IEnrollmentRepository enrollmentRepository)
{
    public async Task<CourseContentAccessResult> ForReadAsync(Guid courseId, CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not { } userId)
        {
            return CourseContentAccessResult.Denied(CourseContentAccessError.NotFound);
        }

        var course = await courseRepository.GetByIdAsync(courseId, cancellationToken);
        if (course is null)
        {
            return CourseContentAccessResult.Denied(CourseContentAccessError.NotFound);
        }

        if (IsStaff(course, userId))
        {
            return CourseContentAccessResult.Allowed(course, isStaff: true);
        }

        if (currentUser.IsInRole("Student"))
        {
            var enrollment = await enrollmentRepository.GetByCourseAndStudentAsync(
                courseId,
                userId,
                cancellationToken);

            if (enrollment is { Status: EnrollmentStatus.Active })
            {
                return CourseContentAccessResult.Allowed(course, isStaff: false);
            }
        }

        return CourseContentAccessResult.Denied(CourseContentAccessError.NotFound);
    }

    public async Task<CourseContentAccessResult> ForChangeAsync(Guid courseId, CancellationToken cancellationToken)
    {
        var read = await ForReadAsync(courseId, cancellationToken);
        if (!read.Succeeded)
        {
            return read;
        }

        if (!read.IsStaff)
        {
            return CourseContentAccessResult.Denied(CourseContentAccessError.Forbidden);
        }

        if (read.Course!.Status == CourseStatus.Archived)
        {
            return CourseContentAccessResult.Denied(CourseContentAccessError.CourseArchived);
        }

        return read;
    }

    private bool IsStaff(Course course, Guid userId) =>
        currentUser.IsInRole("Admin") ||
        (currentUser.IsInRole("Teacher") && course.TeacherId == userId);
}

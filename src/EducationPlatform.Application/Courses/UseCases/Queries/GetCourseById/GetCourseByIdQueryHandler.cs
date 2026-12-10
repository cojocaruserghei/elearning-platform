using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Models;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.Courses.UseCases.Queries.GetCourseById;

/// <summary>
/// Returns the course when the caller may see it, otherwise null, so a hidden course looks exactly like a
/// missing one (404). Students see Published courses, plus any course they have an Active enrollment in,
/// read-only (FR-012), which matches the course list (FR-009). The teacher's name comes with it, and for Admins
/// whether the teacher is active (027 research R7).
/// </summary>
public sealed class GetCourseByIdQueryHandler(
    ICurrentUser currentUser,
    ICourseRepository courseRepository,
    IEnrollmentRepository enrollmentRepository,
    IUserProfileRepository userProfiles)
    : IRequestHandler<GetCourseByIdQuery, CourseDetails?>
{
    public async Task<CourseDetails?> Handle(
        GetCourseByIdQuery request,
        CancellationToken cancellationToken)
    {
        var course = await FindVisibleCourseAsync(request, cancellationToken);

        if (course is null)
        {
            return null;
        }

        var teacher = await userProfiles.GetSummaryAsync(course.TeacherId, cancellationToken);
        var displayName = string.IsNullOrWhiteSpace(teacher?.DisplayName) ? null : teacher.DisplayName;

        return new CourseDetails(
            course,
            displayName,
            currentUser.IsInRole("Admin") ? (teacher?.IsActive ?? false) : (bool?)null);
    }

    private async Task<Course?> FindVisibleCourseAsync(
        GetCourseByIdQuery request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return null;
        }

        var course = await courseRepository.GetByIdAsync(
            request.Id,
            cancellationToken);

        if (course is null)
        {
            return null;
        }

        if (currentUser.IsInRole("Admin"))
        {
            return course;
        }

        if (currentUser.IsInRole("Teacher"))
        {
            return course.TeacherId == currentUser.UserId
                ? course
                : null;
        }

        if (currentUser.IsInRole("Student"))
        {
            if (course.Status == CourseStatus.Published)
            {
                return course;
            }

            var enrollment = await enrollmentRepository.GetByCourseAndStudentAsync(
                course.Id,
                currentUser.UserId.Value,
                cancellationToken);

            return enrollment?.Status == EnrollmentStatus.Active
                ? course
                : null;
        }

        return null;
    }
}

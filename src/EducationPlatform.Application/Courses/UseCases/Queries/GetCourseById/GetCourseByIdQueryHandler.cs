using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.Courses.UseCases.Queries.GetCourseById;

/// <summary>
/// Returns the course when the caller may see it, otherwise null, so a hidden course looks exactly like a
/// missing one (404). Students see Published courses, plus any course they have an Active enrollment in,
/// read-only (FR-012), which matches the course list (FR-009).
/// </summary>
public sealed class GetCourseByIdQueryHandler(
    ICurrentUser currentUser,
    ICourseRepository courseRepository,
    IEnrollmentRepository enrollmentRepository)
    : IRequestHandler<GetCourseByIdQuery, Course?>
{
    public async Task<Course?> Handle(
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

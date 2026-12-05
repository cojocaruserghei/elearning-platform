using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using MediatR;

namespace EducationPlatform.Application.Enrollments.UseCases.Queries.GetCourseRoster;

/// <summary>
/// FR-009c: the owning teacher or an admin reads a course's roster, in any course status. Only admins
/// get each student's email (014 FR-005).
/// </summary>
public sealed class GetCourseRosterQueryHandler(
    ICurrentUser currentUser,
    ICourseRepository courseRepository,
    IEnrollmentRepository enrollmentRepository)
    : IRequestHandler<GetCourseRosterQuery, GetCourseRosterResult>
{
    public async Task<GetCourseRosterResult> Handle(
        GetCourseRosterQuery request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated ||
            currentUser.UserId is null ||
            !(currentUser.IsInRole("Admin") || currentUser.IsInRole("Teacher")))
        {
            return GetCourseRosterResult.Failure(GetCourseRosterError.Forbidden);
        }

        var course = await courseRepository.GetByIdAsync(
            request.CourseId,
            cancellationToken);

        if (course is null)
        {
            return GetCourseRosterResult.Failure(GetCourseRosterError.CourseNotFound);
        }

        var isAdmin = currentUser.IsInRole("Admin");

        if (!isAdmin && course.TeacherId != currentUser.UserId.Value)
        {
            return GetCourseRosterResult.Failure(GetCourseRosterError.Forbidden);
        }

        var (items, totalCount) = await enrollmentRepository.GetRosterAsync(
            request.CourseId,
            request.PageNumber,
            request.PageSize,
            cancellationToken);

        var visibleItems = isAdmin
            ? items
            : items.Select(entry => entry with { Email = null }).ToList();

        return GetCourseRosterResult.Success(
            visibleItems,
            totalCount,
            request.PageNumber,
            request.PageSize);
    }
}

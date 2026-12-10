using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Models;
using MediatR;

namespace EducationPlatform.Application.Courses.UseCases.Queries.GetCourses;

public sealed class GetCoursesQueryHandler(
    ICurrentUser currentUser,
    ICourseRepository courseRepository)
    : IRequestHandler<GetCoursesQuery, GetCoursesResult>
{
    public async Task<GetCoursesResult> Handle(
        GetCoursesQuery request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return EmptyResult(request);
        }

        Guid? teacherId = null;
        Guid? visibleToStudentId = null;
        var isAdmin = currentUser.IsInRole("Admin");

        if (isAdmin)
        {
            // Administrators can see all courses.
        }
        else if (currentUser.IsInRole("Teacher"))
        {
            teacherId = currentUser.UserId;
        }
        else if (currentUser.IsInRole("Student"))
        {
            // Published courses, plus any course the student is actively enrolled in.
            visibleToStudentId = currentUser.UserId;
        }
        else
        {
            return EmptyResult(request);
        }

        // 016: the filter narrows what the role already allows; an empty search means none.
        var filter = new CourseListFilter(
            string.IsNullOrWhiteSpace(request.Search) ? null : request.Search.Trim(),
            request.Status,
            request.TeacherId,
            request.Sort,
            InactiveTeacherOnly: isAdmin && request.InactiveTeacher);

        var (items, totalCount) = await courseRepository.GetPageAsync(
            teacherId,
            visibleToStudentId,
            filter,
            request.PageNumber,
            request.PageSize,
            cancellationToken);

        // 027 research R7: the teacher's account status is for Admins only.
        if (!isAdmin)
        {
            items = items.Select(item => item with { TeacherIsActive = null }).ToList();
        }

        return new GetCoursesResult(
            items,
            totalCount,
            request.PageNumber,
            request.PageSize);
    }

    private static GetCoursesResult EmptyResult(GetCoursesQuery request)
    {
        return new GetCoursesResult(
            [],
            0,
            request.PageNumber,
            request.PageSize);
    }
}

using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Enrollments.DTO;
using EducationPlatform.Application.Enrollments.Interfaces;
using MediatR;

namespace EducationPlatform.Application.Enrollments.UseCases.Queries.GetTeacherStudents;

/// <summary>
/// 018 US4: everyone who is or was enrolled in a course the caller teaches (FR-012). The caller must have
/// the Teacher role (research R4). Teachers never get a student's email, and so cannot search by it
/// (014 FR-005); an Admin who also teaches gets both.
/// </summary>
public sealed class GetTeacherStudentsQueryHandler(
    ICurrentUser currentUser,
    IEnrollmentRepository enrollmentRepository)
    : IRequestHandler<GetTeacherStudentsQuery, GetTeacherStudentsResult>
{
    public async Task<GetTeacherStudentsResult> Handle(
        GetTeacherStudentsQuery request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated ||
            currentUser.UserId is null ||
            !currentUser.IsInRole("Teacher"))
        {
            return GetTeacherStudentsResult.Failure(GetTeacherStudentsError.Forbidden);
        }

        var isAdmin = currentUser.IsInRole("Admin");
        var search = string.IsNullOrWhiteSpace(request.Search) ? null : request.Search.Trim();

        var filter = new TeacherStudentFilter(
            search,
            request.CourseId,
            request.Status,
            request.Page,
            request.PageSize,
            SearchEmail: isAdmin);

        var (items, totalCount, courses) = await enrollmentRepository.GetTeacherStudentsPageAsync(
            currentUser.UserId.Value,
            filter,
            cancellationToken);

        var visibleItems = isAdmin
            ? items
            : items.Select(student => student with { Email = null }).ToList();

        return GetTeacherStudentsResult.Success(
            visibleItems,
            courses,
            totalCount,
            request.Page,
            request.PageSize);
    }
}

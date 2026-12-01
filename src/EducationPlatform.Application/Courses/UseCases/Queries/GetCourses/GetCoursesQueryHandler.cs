using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Domain.Enums;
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
        if (request.PageNumber < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.PageNumber),
                "Page number must be greater than zero.");
        }

        if (request.PageSize is < 1 or > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.PageSize),
                "Page size must be between 1 and 100.");
        }

        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return EmptyResult(request);
        }

        Guid? teacherId = null;
        CourseStatus? status = null;

        if (currentUser.IsInRole("Admin"))
        {
            // Administrators can see all courses.
        }
        else if (currentUser.IsInRole("Teacher"))
        {
            teacherId = currentUser.UserId;
        }
        else if (currentUser.IsInRole("Student"))
        {
            status = CourseStatus.Published;
        }
        else
        {
            return EmptyResult(request);
        }

        var (items, totalCount) = await courseRepository.GetPageAsync(
            teacherId,
            status,
            request.PageNumber,
            request.PageSize,
            cancellationToken);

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

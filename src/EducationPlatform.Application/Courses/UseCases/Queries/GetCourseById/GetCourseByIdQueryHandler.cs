using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Domain.Entities;
using MediatR;

namespace EducationPlatform.Application.Courses.UseCases.Queries.GetCourseById;

public sealed class GetCourseByIdQueryHandler(
    ICurrentUser currentUser,
    ICourseRepository courseRepository)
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
            return course.Status == EducationPlatform.Domain.Enums.CourseStatus.Published
                ? course
                : null;
        }

        return null;
    }
}

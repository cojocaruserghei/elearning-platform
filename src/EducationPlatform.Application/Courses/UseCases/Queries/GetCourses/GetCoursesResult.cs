using EducationPlatform.Application.Courses.Models;

namespace EducationPlatform.Application.Courses.UseCases.Queries.GetCourses;

public sealed record GetCoursesResult(
    IReadOnlyList<CourseListItem> Items,
    int TotalCount,
    int PageNumber,
    int PageSize)
{
    public int TotalPages =>
        (int)Math.Ceiling((double)TotalCount / PageSize);
}

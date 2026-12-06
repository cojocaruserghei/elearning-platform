using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.Courses.UseCases.Queries.GetCourses;

public sealed record GetCoursesQuery(
    int PageNumber = 1,
    int PageSize = 10,
    string? Search = null,
    CourseStatus? Status = null,
    Guid? TeacherId = null) : IRequest<GetCoursesResult>;

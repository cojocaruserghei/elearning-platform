using MediatR;

namespace EducationPlatform.Application.Courses.UseCases.Queries.GetCourses;

public sealed record GetCoursesQuery(
    int PageNumber = 1,
    int PageSize = 10) : IRequest<GetCoursesResult>;

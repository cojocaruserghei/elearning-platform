using MediatR;

namespace EducationPlatform.Application.Enrollments.UseCases.Queries.GetCourseRoster;

public sealed record GetCourseRosterQuery(
    Guid CourseId,
    int PageNumber = 1,
    int PageSize = 20)
    : IRequest<GetCourseRosterResult>;

using MediatR;

namespace EducationPlatform.Application.CourseSessions.UseCases.Queries.GetCourseSessions;

public sealed record GetCourseSessionsQuery(Guid CourseId)
    : IRequest<GetCourseSessionsResult>;

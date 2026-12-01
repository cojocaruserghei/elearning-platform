using MediatR;

namespace EducationPlatform.Application.CourseSessions.UseCases.Queries.GetMyCourseSessions;

public sealed record GetMyCourseSessionsQuery
    : IRequest<GetMyCourseSessionsResult>;

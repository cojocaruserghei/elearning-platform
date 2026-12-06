using EducationPlatform.Application.CourseSessions.UseCases.Queries.GetLiveCourseSessions;

namespace EducationPlatform.Api.Endpoints.CourseSessions.DTO;

public sealed class GetLiveCourseSessionsRequest
{
    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = GetLiveCourseSessionsQuery.DefaultPageSize;
}

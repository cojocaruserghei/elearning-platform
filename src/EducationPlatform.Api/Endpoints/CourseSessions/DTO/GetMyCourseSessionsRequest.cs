namespace EducationPlatform.Api.Endpoints.CourseSessions.DTO;

/// <summary>
/// Query string of <c>GET /api/me/course-sessions</c> (003 FR-013). <see cref="Status"/> may repeat
/// (<c>?status=Scheduled&amp;status=Live</c>); none means every status (010 research R1). It binds as text
/// because FastEndpoints can't bind a repeated enum value into a list; the endpoint parses the names.
/// </summary>
public sealed class GetMyCourseSessionsRequest
{
    public DateTimeOffset? From { get; set; }

    public DateTimeOffset? To { get; set; }

    public List<string>? Status { get; set; }
}

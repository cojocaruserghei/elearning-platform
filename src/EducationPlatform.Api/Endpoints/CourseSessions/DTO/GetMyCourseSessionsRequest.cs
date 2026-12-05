using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Api.Endpoints.CourseSessions.DTO;

/// <summary>Query string of <c>GET /api/me/course-sessions</c> (003 FR-013).</summary>
public sealed class GetMyCourseSessionsRequest
{
    public DateTimeOffset? From { get; set; }

    public DateTimeOffset? To { get; set; }

    public CourseSessionStatus? Status { get; set; }
}

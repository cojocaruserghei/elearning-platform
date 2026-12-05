using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Api.Endpoints.CourseInvitations.DTO;

/// <summary>Route and query string of <c>GET /api/courses/{id}/invitations</c>.</summary>
public sealed class GetCourseInvitationsRequest
{
    public Guid Id { get; set; }

    /// <summary>The shown status to keep, if any.</summary>
    public InvitationStatus? Status { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 20;
}

namespace EducationPlatform.Api.Endpoints.CourseInvitations.DTO;

/// <summary>The route of <c>POST /api/courses/{id}/invitations/{invitationId}/revoke</c>.</summary>
public sealed class RevokeCourseInvitationRequest
{
    public Guid Id { get; set; }

    public Guid InvitationId { get; set; }
}

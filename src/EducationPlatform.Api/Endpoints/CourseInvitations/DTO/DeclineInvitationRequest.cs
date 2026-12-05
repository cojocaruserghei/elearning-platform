namespace EducationPlatform.Api.Endpoints.CourseInvitations.DTO;

/// <summary>The route of <c>POST /api/me/invitations/{invitationId}/decline</c>.</summary>
public sealed class DeclineInvitationRequest
{
    public Guid InvitationId { get; set; }
}

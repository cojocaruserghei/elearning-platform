namespace EducationPlatform.Api.Endpoints.CourseInvitations.DTO;

/// <summary>The route of <c>GET /api/invitations/{token}</c>.</summary>
public sealed class GetInvitationPreviewRequest
{
    public string Token { get; set; } = string.Empty;
}

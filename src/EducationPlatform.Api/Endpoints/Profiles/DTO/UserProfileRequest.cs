namespace EducationPlatform.Api.Endpoints.Profiles.DTO;

/// <summary>The route of <c>GET /api/users/{id}/profile</c>.</summary>
public sealed class UserProfileRequest
{
    public Guid Id { get; set; }
}

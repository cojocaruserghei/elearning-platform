using EducationPlatform.Application.Profiles.Models;

namespace EducationPlatform.Api.Endpoints.Profiles.DTO;

/// <summary>
/// <c>GET /api/users/{id}/profile</c> for a linked teacher (research R6). It has no email, language,
/// registration date, role or status property at all (SC-001).
/// </summary>
public sealed record LimitedUserProfileResponse(
    string View,
    Guid Id,
    string DisplayName,
    string? AvatarUrl,
    string? Bio)
{
    public static LimitedUserProfileResponse From(LimitedUserProfile profile, string? avatarUrl) =>
        new("Limited", profile.Id, profile.DisplayName, avatarUrl, profile.Bio);
}

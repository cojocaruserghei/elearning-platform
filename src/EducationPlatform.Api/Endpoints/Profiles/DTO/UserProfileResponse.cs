using EducationPlatform.Application.Profiles.Models;

namespace EducationPlatform.Api.Endpoints.Profiles.DTO;

/// <summary>
/// <c>GET /api/users/{id}/profile</c> for the user themself and Admins: the full profile, without the
/// avatar scan status (contracts/profiles-api.md).
/// </summary>
public sealed record UserProfileResponse(
    string View,
    Guid Id,
    string DisplayName,
    string Email,
    string? AvatarUrl,
    string? Bio,
    string? PreferredLanguage,
    DateTimeOffset CreatedAt,
    IReadOnlyList<string> Roles,
    bool IsActive)
{
    public static UserProfileResponse From(UserProfile profile, string? avatarUrl) =>
        new(
            "Full",
            profile.Id,
            profile.DisplayName,
            profile.Email,
            avatarUrl,
            profile.Bio,
            profile.PreferredLanguage,
            profile.CreatedAt,
            profile.Roles,
            profile.IsActive);
}

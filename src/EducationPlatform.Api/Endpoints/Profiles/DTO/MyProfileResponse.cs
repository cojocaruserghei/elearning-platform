using EducationPlatform.Application.Profiles.Models;

namespace EducationPlatform.Api.Endpoints.Profiles.DTO;

/// <summary><c>GET /api/me/profile</c>: the caller's own full profile (014 US1 AC1).</summary>
public sealed record MyProfileResponse(
    Guid Id,
    string DisplayName,
    string Email,
    string? AvatarUrl,
    string? AvatarStatus,
    string? Bio,
    string? PreferredLanguage,
    DateTimeOffset CreatedAt,
    IReadOnlyList<string> Roles,
    bool IsActive)
{
    public static MyProfileResponse From(UserProfile profile, string? avatarUrl) =>
        new(
            profile.Id,
            profile.DisplayName,
            profile.Email,
            avatarUrl,
            profile.AvatarStatus?.ToString(),
            profile.Bio,
            profile.PreferredLanguage,
            profile.CreatedAt,
            profile.Roles,
            profile.IsActive);
}

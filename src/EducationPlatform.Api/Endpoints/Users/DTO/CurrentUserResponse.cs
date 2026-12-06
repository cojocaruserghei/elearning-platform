using EducationPlatform.Application.Identity.DTO;

namespace EducationPlatform.Api.Endpoints.Users.DTO;

/// <summary>
/// <c>GET /api/users/me</c>: the signed-in user's own account. <see cref="AvatarUrl"/> is a signed link or
/// null; <see cref="PreferredLanguage"/> is en, ro, ru or null (014).
/// </summary>
public sealed record CurrentUserResponse(
    Guid Id,
    string Email,
    string UserName,
    string DisplayName,
    bool EmailConfirmed,
    IReadOnlyList<string> Roles,
    string? AvatarUrl,
    string? PreferredLanguage)
{
    public static CurrentUserResponse From(UserAccount user, string? avatarUrl) =>
        new(
            user.Id,
            user.Email,
            user.UserName,
            user.DisplayName,
            user.EmailConfirmed,
            user.Roles,
            avatarUrl,
            user.PreferredLanguage);
}

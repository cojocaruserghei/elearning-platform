using EducationPlatform.Application.Identity.DTO;

namespace EducationPlatform.Api.Endpoints.Users.DTO;

/// <summary>
/// A user as admins see it: in the list, the detail, and the result of a role, status or unlock
/// change. <see cref="Roles"/> are the stored role names. 014 adds <see cref="AvatarUrl"/> (signed, or
/// null) and <see cref="CreatedAt"/>.
/// </summary>
public sealed record UserResponse(
    Guid Id,
    string Email,
    string UserName,
    string DisplayName,
    bool EmailConfirmed,
    bool IsActive,
    DateTimeOffset? LockoutEnd,
    IReadOnlyList<string> Roles,
    string? AvatarUrl,
    DateTimeOffset CreatedAt)
{
    public static UserResponse From(UserAccount user, string? avatarUrl) =>
        new(
            user.Id,
            user.Email,
            user.UserName,
            user.DisplayName,
            user.EmailConfirmed,
            user.IsActive,
            user.LockoutEnd,
            user.Roles,
            avatarUrl,
            user.CreatedAt);
}

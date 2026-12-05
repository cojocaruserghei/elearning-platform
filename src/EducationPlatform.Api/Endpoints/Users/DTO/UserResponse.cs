using EducationPlatform.Application.Identity.DTO;

namespace EducationPlatform.Api.Endpoints.Users.DTO;

/// <summary>
/// A user as admins see it: in the list, the detail, and the result of a role, status or unlock
/// change. <see cref="Roles"/> are the stored role names.
/// </summary>
public sealed record UserResponse(
    Guid Id,
    string Email,
    string UserName,
    string DisplayName,
    bool EmailConfirmed,
    bool IsActive,
    DateTimeOffset? LockoutEnd,
    IReadOnlyList<string> Roles)
{
    public static UserResponse From(UserAccount user) =>
        new(
            user.Id,
            user.Email,
            user.UserName,
            user.DisplayName,
            user.EmailConfirmed,
            user.IsActive,
            user.LockoutEnd,
            user.Roles);
}

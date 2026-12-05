using EducationPlatform.Application.Identity.DTO;

namespace EducationPlatform.Api.Endpoints.Users.DTO;

/// <summary><c>GET /api/users/me</c>: the signed-in user's own account.</summary>
public sealed record CurrentUserResponse(
    Guid Id,
    string Email,
    string UserName,
    string DisplayName,
    bool EmailConfirmed,
    IReadOnlyList<string> Roles)
{
    public static CurrentUserResponse From(UserAccount user) =>
        new(
            user.Id,
            user.Email,
            user.UserName,
            user.DisplayName,
            user.EmailConfirmed,
            user.Roles);
}

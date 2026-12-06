using EducationPlatform.Application.Identity.DTO;

namespace EducationPlatform.Application.Identity.UseCases.Queries.GetCurrentUser;

public sealed record GetCurrentUserResult(
    bool Succeeded,
    UserAccount? User,
    GetCurrentUserError? Error,
    string? AvatarUrl = null)
{
    /// <param name="avatarUrl">A signed link to the avatar, or null for initials (014).</param>
    public static GetCurrentUserResult Success(UserAccount user, string? avatarUrl = null) =>
        new(true, user, null, avatarUrl);

    public static GetCurrentUserResult Failure(GetCurrentUserError error) =>
        new(false, null, error);
}

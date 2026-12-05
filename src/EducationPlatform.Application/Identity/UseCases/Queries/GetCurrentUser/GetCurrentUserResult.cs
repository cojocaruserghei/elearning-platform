using EducationPlatform.Application.Identity.DTO;

namespace EducationPlatform.Application.Identity.UseCases.Queries.GetCurrentUser;

public sealed record GetCurrentUserResult(
    bool Succeeded,
    UserAccount? User,
    GetCurrentUserError? Error)
{
    public static GetCurrentUserResult Success(UserAccount user) =>
        new(true, user, null);

    public static GetCurrentUserResult Failure(GetCurrentUserError error) =>
        new(false, null, error);
}

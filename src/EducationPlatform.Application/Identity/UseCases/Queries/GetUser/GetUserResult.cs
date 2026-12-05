using EducationPlatform.Application.Identity.DTO;

namespace EducationPlatform.Application.Identity.UseCases.Queries.GetUser;

public sealed record GetUserResult(
    bool Succeeded,
    UserAccount? User,
    GetUserError? Error)
{
    public static GetUserResult Success(UserAccount user) =>
        new(true, user, null);

    public static GetUserResult Failure(GetUserError error) =>
        new(false, null, error);
}

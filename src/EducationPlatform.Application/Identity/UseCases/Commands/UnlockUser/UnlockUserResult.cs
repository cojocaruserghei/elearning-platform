namespace EducationPlatform.Application.Identity.UseCases.Commands.UnlockUser;

public sealed record UnlockUserResult(
    bool Succeeded,
    UnlockUserError? Error)
{
    public static UnlockUserResult Success() =>
        new(true, null);

    public static UnlockUserResult Failure(UnlockUserError error) =>
        new(false, error);
}

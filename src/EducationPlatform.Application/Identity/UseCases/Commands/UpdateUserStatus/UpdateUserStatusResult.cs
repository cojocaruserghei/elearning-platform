using EducationPlatform.Application.Identity.DTO;

namespace EducationPlatform.Application.Identity.UseCases.Commands.UpdateUserStatus;

public sealed record UpdateUserStatusResult(
    bool Succeeded,
    UserAccount? User,
    UpdateUserStatusError? Error)
{
    public static UpdateUserStatusResult Success(UserAccount user) =>
        new(true, user, null);

    public static UpdateUserStatusResult Failure(UpdateUserStatusError error) =>
        new(false, null, error);
}

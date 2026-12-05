using EducationPlatform.Application.Identity.DTO;

namespace EducationPlatform.Application.Identity.UseCases.Commands.UpdateUserRoles;

public sealed record UpdateUserRolesResult(
    bool Succeeded,
    UserAccount? User,
    UpdateUserRolesError? Error)
{
    public static UpdateUserRolesResult Success(UserAccount user) =>
        new(true, user, null);

    public static UpdateUserRolesResult Failure(UpdateUserRolesError error) =>
        new(false, null, error);
}

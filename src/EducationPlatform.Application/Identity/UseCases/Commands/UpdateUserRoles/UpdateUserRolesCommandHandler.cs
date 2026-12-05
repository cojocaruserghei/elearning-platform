using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Identity.DTO;
using EducationPlatform.Application.Identity.Interfaces;
using MediatR;

namespace EducationPlatform.Application.Identity.UseCases.Commands.UpdateUserRoles;

public sealed class UpdateUserRolesCommandHandler(
    ICurrentUser currentUser,
    IIdentityService identityService)
    : IRequestHandler<UpdateUserRolesCommand, UpdateUserRolesResult>
{
    public async Task<UpdateUserRolesResult> Handle(
        UpdateUserRolesCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(IdentityRules.AdminRole))
        {
            return UpdateUserRolesResult.Failure(UpdateUserRolesError.Forbidden);
        }

        if (currentUser.UserId == request.UserId)
        {
            return UpdateUserRolesResult.Failure(UpdateUserRolesError.CannotChangeOwnRoles);
        }

        var outcome = await identityService.SetRolesAsync(
            request.UserId,
            request.Roles.Select(role => role.Trim()).ToArray(),
            cancellationToken);

        var error = outcome switch
        {
            RoleChangeOutcome.Updated => (UpdateUserRolesError?)null,
            RoleChangeOutcome.UserNotFound => UpdateUserRolesError.UserNotFound,
            RoleChangeOutcome.UnknownRole => UpdateUserRolesError.UnknownRole,
            RoleChangeOutcome.LastActiveAdmin => UpdateUserRolesError.LastActiveAdmin,
            RoleChangeOutcome.ConcurrentChange => UpdateUserRolesError.ConcurrentChange,
            _ => throw new InvalidOperationException($"Unexpected role change outcome: {outcome}")
        };

        if (error is not null)
        {
            return UpdateUserRolesResult.Failure(error.Value);
        }

        // Reads the stored role names back (005 Gap 9).
        var user = await identityService.FindByIdAsync(request.UserId, cancellationToken);

        return user is null
            ? UpdateUserRolesResult.Failure(UpdateUserRolesError.UserNotFound)
            : UpdateUserRolesResult.Success(user);
    }
}

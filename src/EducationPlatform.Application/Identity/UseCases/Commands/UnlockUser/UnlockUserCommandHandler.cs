using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Identity.Interfaces;
using MediatR;

namespace EducationPlatform.Application.Identity.UseCases.Commands.UnlockUser;

public sealed class UnlockUserCommandHandler(
    ICurrentUser currentUser,
    IIdentityService identityService)
    : IRequestHandler<UnlockUserCommand, UnlockUserResult>
{
    public async Task<UnlockUserResult> Handle(
        UnlockUserCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(IdentityRules.AdminRole))
        {
            return UnlockUserResult.Failure(UnlockUserError.Forbidden);
        }

        return await identityService.UnlockAsync(request.UserId, cancellationToken)
            ? UnlockUserResult.Success()
            : UnlockUserResult.Failure(UnlockUserError.UserNotFound);
    }
}

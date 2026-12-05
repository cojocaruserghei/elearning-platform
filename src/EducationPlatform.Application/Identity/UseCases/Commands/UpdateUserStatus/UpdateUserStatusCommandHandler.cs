using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Identity.DTO;
using EducationPlatform.Application.Identity.Interfaces;
using MediatR;

namespace EducationPlatform.Application.Identity.UseCases.Commands.UpdateUserStatus;

public sealed class UpdateUserStatusCommandHandler(
    ICurrentUser currentUser,
    IIdentityService identityService)
    : IRequestHandler<UpdateUserStatusCommand, UpdateUserStatusResult>
{
    public async Task<UpdateUserStatusResult> Handle(
        UpdateUserStatusCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(IdentityRules.AdminRole))
        {
            return UpdateUserStatusResult.Failure(UpdateUserStatusError.Forbidden);
        }

        if (currentUser.UserId == request.UserId && !request.IsActive)
        {
            return UpdateUserStatusResult.Failure(UpdateUserStatusError.CannotDeactivateSelf);
        }

        var outcome = await identityService.SetActiveAsync(
            request.UserId,
            request.IsActive,
            cancellationToken);

        var error = outcome switch
        {
            StatusChangeOutcome.Updated => (UpdateUserStatusError?)null,
            StatusChangeOutcome.UserNotFound => UpdateUserStatusError.UserNotFound,
            StatusChangeOutcome.LastActiveAdmin => UpdateUserStatusError.LastActiveAdmin,
            StatusChangeOutcome.ConcurrentChange => UpdateUserStatusError.ConcurrentChange,
            _ => throw new InvalidOperationException($"Unexpected status change outcome: {outcome}")
        };

        if (error is not null)
        {
            return UpdateUserStatusResult.Failure(error.Value);
        }

        var user = await identityService.FindByIdAsync(request.UserId, cancellationToken);

        return user is null
            ? UpdateUserStatusResult.Failure(UpdateUserStatusError.UserNotFound)
            : UpdateUserStatusResult.Success(user);
    }
}

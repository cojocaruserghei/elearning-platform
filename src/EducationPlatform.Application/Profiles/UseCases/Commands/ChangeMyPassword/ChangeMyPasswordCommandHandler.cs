using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Identity.DTO;
using EducationPlatform.Application.Identity.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EducationPlatform.Application.Profiles.UseCases.Commands.ChangeMyPassword;

/// <summary>
/// Changes the caller's password (US1 AC5, research R7). The security stamp changes, every refresh token is
/// revoked, and this session gets a new pair, so only the other sessions end. The passwords are never logged.
/// </summary>
public sealed class ChangeMyPasswordCommandHandler(
    ICurrentUser currentUser,
    IIdentityService identityService,
    IAuthTokenService authTokens,
    ILogger<ChangeMyPasswordCommandHandler> logger)
    : IRequestHandler<ChangeMyPasswordCommand, ChangeMyPasswordResult>
{
    public async Task<ChangeMyPasswordResult> Handle(ChangeMyPasswordCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ChangeMyPasswordResult.Failure(ChangeMyPasswordError.NotFound);
        }

        var outcome = await identityService.ChangePasswordAsync(
            userId,
            request.CurrentPassword,
            request.NewPassword,
            cancellationToken);

        switch (outcome.Status)
        {
            case PasswordChangeStatus.WrongPassword:
                return ChangeMyPasswordResult.Failure(ChangeMyPasswordError.WrongPassword);
            case PasswordChangeStatus.Rejected:
                return ChangeMyPasswordResult.Failure(ChangeMyPasswordError.Rejected, outcome.Errors);
            case PasswordChangeStatus.NotFound:
                return ChangeMyPasswordResult.Failure(ChangeMyPasswordError.NotFound);
        }

        await authTokens.RevokeAllAsync(userId, cancellationToken);
        var tokens = await authTokens.IssueAsync(userId, cancellationToken);

        logger.LogInformation("User {UserId} changed their password; their other sessions were signed out.", userId);

        return ChangeMyPasswordResult.Success(tokens);
    }
}

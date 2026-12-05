using EducationPlatform.Application.Identity.Interfaces;
using MediatR;

namespace EducationPlatform.Application.Identity.UseCases.Commands.RefreshTokens;

public sealed class RefreshTokensCommandHandler(
    IIdentityService identityService,
    IAuthTokenService authTokenService)
    : IRequestHandler<RefreshTokensCommand, RefreshTokensResult>
{
    public async Task<RefreshTokensResult> Handle(
        RefreshTokensCommand request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return RefreshTokensResult.Failure(RefreshTokensError.InvalidRefreshToken);
        }

        // Revokes the token, whatever happens next.
        var userId = await authTokenService.RedeemAsync(request.RefreshToken, cancellationToken);

        if (userId is null)
        {
            return RefreshTokensResult.Failure(RefreshTokensError.InvalidRefreshToken);
        }

        var user = await identityService.FindByIdAsync(userId.Value, cancellationToken);

        if (user is not { IsActive: true })
        {
            return RefreshTokensResult.Failure(RefreshTokensError.InvalidRefreshToken);
        }

        var tokens = await authTokenService.IssueAsync(userId.Value, cancellationToken);

        return RefreshTokensResult.Success(tokens);
    }
}

using EducationPlatform.Application.Identity.Interfaces;
using MediatR;

namespace EducationPlatform.Application.Identity.UseCases.Commands.Login;

public sealed class LoginCommandHandler(
    IIdentityService identityService,
    IAuthTokenService authTokenService)
    : IRequestHandler<LoginCommand, LoginResult>
{
    public async Task<LoginResult> Handle(
        LoginCommand request,
        CancellationToken cancellationToken)
    {
        var userId = await identityService.CheckPasswordAsync(
            request.Email.Trim(),
            request.Password,
            cancellationToken);

        if (userId is null)
        {
            return LoginResult.Failure(LoginError.InvalidCredentials);
        }

        var tokens = await authTokenService.IssueAsync(userId.Value, cancellationToken);

        return LoginResult.Success(tokens);
    }
}

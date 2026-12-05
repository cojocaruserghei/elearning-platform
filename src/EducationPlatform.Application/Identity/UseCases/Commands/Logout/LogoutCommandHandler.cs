using EducationPlatform.Application.Identity.Interfaces;
using MediatR;

namespace EducationPlatform.Application.Identity.UseCases.Commands.Logout;

public sealed class LogoutCommandHandler(IAuthTokenService authTokenService)
    : IRequestHandler<LogoutCommand>
{
    public async Task Handle(
        LogoutCommand request,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            await authTokenService.RevokeAsync(request.RefreshToken, cancellationToken);
        }
    }
}

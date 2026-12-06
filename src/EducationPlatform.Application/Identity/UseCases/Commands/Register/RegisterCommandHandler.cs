using EducationPlatform.Application.Identity.Interfaces;
using MediatR;

namespace EducationPlatform.Application.Identity.UseCases.Commands.Register;

public sealed class RegisterCommandHandler(
    IIdentityService identityService,
    IAuthTokenService authTokenService)
    : IRequestHandler<RegisterCommand, RegisterResult>
{
    public async Task<RegisterResult> Handle(
        RegisterCommand request,
        CancellationToken cancellationToken)
    {
        var email = request.Email.Trim();

        var displayName = string.IsNullOrWhiteSpace(request.DisplayName)
            ? email
            : request.DisplayName.Trim();

        var userId = await identityService.CreateStudentAsync(
            email,
            request.Password,
            displayName,
            request.PreferredLanguage,
            cancellationToken);

        if (userId is null)
        {
            return RegisterResult.Failure(RegisterError.EmailAlreadyRegistered);
        }

        // FR-001a: the same result as login.
        var tokens = await authTokenService.IssueAsync(userId.Value, cancellationToken);

        return RegisterResult.Success(tokens);
    }
}

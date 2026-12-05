using EducationPlatform.Application.Identity.UseCases.Commands.RefreshTokens;
using FluentValidation;

namespace EducationPlatform.Application.Identity.UseCases.Commands.Logout;

public sealed class LogoutCommandValidator : AbstractValidator<LogoutCommand>
{
    public LogoutCommandValidator()
    {
        RuleFor(x => x.RefreshToken)
            .MaximumLength(RefreshTokensCommandValidator.MaxRefreshTokenLength);
    }
}

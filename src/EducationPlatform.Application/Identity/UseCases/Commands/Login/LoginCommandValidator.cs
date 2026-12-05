using FluentValidation;

namespace EducationPlatform.Application.Identity.UseCases.Commands.Login;

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    /// <summary>Long enough for any real password; bounds the hashing work per request.</summary>
    public const int MaxPasswordLength = 1024;

    public LoginCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .MaximumLength(IdentityRules.MaxEmailLength);

        RuleFor(x => x.Password)
            .NotEmpty()
            .MaximumLength(MaxPasswordLength);
    }
}

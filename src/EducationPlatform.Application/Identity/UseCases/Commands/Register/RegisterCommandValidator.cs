using FluentValidation;

namespace EducationPlatform.Application.Identity.UseCases.Commands.Register;

public sealed class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    public RegisterCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .MaximumLength(IdentityRules.MaxEmailLength)
            .EmailAddress();

        RuleFor(x => x.Password)
            .MustBeAValidPassword();

        // 005 Gap 14.
        RuleFor(x => x.DisplayName)
            .Must(displayName => displayName is null ||
                                 displayName.Trim().Length <= IdentityRules.MaxDisplayNameLength)
            .WithMessage($"Display name must be at most {IdentityRules.MaxDisplayNameLength} characters.");
    }
}

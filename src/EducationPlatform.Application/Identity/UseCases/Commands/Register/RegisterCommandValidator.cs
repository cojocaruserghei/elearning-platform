using EducationPlatform.Application.Profiles;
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

        // 014 research R8.
        RuleFor(x => x.PreferredLanguage)
            .Must(language => language is null || ProfileRules.IsLanguage(language))
            .WithMessage("The preferred language must be en, ro or ru.");
    }
}

using EducationPlatform.Application.Profiles;
using FluentValidation;

namespace EducationPlatform.Application.Identity.UseCases.Commands.GoogleSignIn;

public sealed class GoogleSignInCommandValidator : AbstractValidator<GoogleSignInCommand>
{
    public GoogleSignInCommandValidator()
    {
        RuleFor(x => x.ProviderKey)
            .NotEmpty()
            .MaximumLength(ExternalLoginProviders.MaxProviderKeyLength);

        RuleFor(x => x.Email)
            .NotEmpty()
            .MaximumLength(IdentityRules.MaxEmailLength)
            .EmailAddress();

        RuleFor(x => x.PreferredLanguage)
            .Must(language => string.IsNullOrEmpty(language) || ProfileRules.IsLanguage(language))
            .WithMessage("The preferred language must be en, ro or ru.");
    }
}

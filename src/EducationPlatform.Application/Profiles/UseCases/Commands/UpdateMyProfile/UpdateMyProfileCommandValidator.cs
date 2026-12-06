using EducationPlatform.Application.Identity;
using FluentValidation;

namespace EducationPlatform.Application.Profiles.UseCases.Commands.UpdateMyProfile;

/// <summary>
/// US1 AC2 and data-model.md <c>ApplicationUser.Bio</c> and <c>ApplicationUser.PreferredLanguage</c>:
/// a display name of 1–256 characters after trimming, a bio of at most 500 after trimming, and a language
/// of en, ro or ru (or none).
/// </summary>
public sealed class UpdateMyProfileCommandValidator : AbstractValidator<UpdateMyProfileCommand>
{
    public UpdateMyProfileCommandValidator()
    {
        RuleFor(command => command.DisplayName)
            .Must(name => !string.IsNullOrWhiteSpace(name))
            .WithMessage("Display name is required.")
            .Must(name => name is null || name.Trim().Length <= IdentityRules.MaxDisplayNameLength)
            .WithMessage($"Display name can be at most {IdentityRules.MaxDisplayNameLength} characters.");

        RuleFor(command => command.Bio)
            .Must(bio => bio is null || bio.Trim().Length <= ProfileRules.MaxBioLength)
            .WithMessage($"Bio can be at most {ProfileRules.MaxBioLength} characters.");

        RuleFor(command => command.PreferredLanguage)
            .Must(language => language is null || ProfileRules.IsLanguage(language))
            .WithMessage("Preferred language must be en, ro or ru.");
    }
}

using FluentValidation;

namespace EducationPlatform.Application.Identity;

internal static class PasswordRules
{
    /// <summary>005 FR-002, the same rules as the ASP.NET Identity options.</summary>
    public static IRuleBuilderOptions<T, string> MustBeAValidPassword<T>(
        this IRuleBuilder<T, string> rule) =>
        rule
            .NotEmpty()
            .MinimumLength(IdentityRules.MinPasswordLength)
            .Matches("[0-9]").WithMessage("Password must contain a digit.")
            .Matches("[A-Z]").WithMessage("Password must contain an uppercase letter.")
            .Matches("[a-z]").WithMessage("Password must contain a lowercase letter.");
}

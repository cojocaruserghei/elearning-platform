using EducationPlatform.Application.Identity;
using FluentValidation;

namespace EducationPlatform.Application.Profiles.UseCases.Commands.ChangeMyPassword;

/// <summary>005 FR-002 for the new password, which must also differ from the current one (research R7).</summary>
public sealed class ChangeMyPasswordCommandValidator : AbstractValidator<ChangeMyPasswordCommand>
{
    public ChangeMyPasswordCommandValidator()
    {
        RuleFor(command => command.CurrentPassword).NotEmpty();

        RuleFor(command => command.NewPassword)
            .MustBeAValidPassword()
            .NotEqual(command => command.CurrentPassword, StringComparer.Ordinal)
            .WithMessage("The new password must differ from the current one.");
    }
}

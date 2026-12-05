using FluentValidation;

namespace EducationPlatform.Application.Identity.UseCases.Commands.UpdateUserRoles;

public sealed class UpdateUserRolesCommandValidator : AbstractValidator<UpdateUserRolesCommand>
{
    public UpdateUserRolesCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty();

        RuleFor(x => x.Roles)
            .NotEmpty()
            .WithMessage("A user must have at least one role.");

        RuleForEach(x => x.Roles)
            .NotEmpty()
            .WithMessage("Role names must not be empty.");

        RuleFor(x => x.Roles)
            .Must(roles => roles
                .Select(role => role?.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count() == roles.Count)
            .When(x => x.Roles is not null)
            .WithMessage("Role names must be unique.");
    }
}

using FluentValidation;

namespace EducationPlatform.Application.Identity.UseCases.Queries.ListUsers;

public sealed class ListUsersQueryValidator : AbstractValidator<ListUsersQuery>
{
    public ListUsersQueryValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThan(0);

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, IdentityRules.MaxPageSize);

        RuleFor(x => x.Search)
            .MaximumLength(IdentityRules.MaxSearchLength);

        RuleFor(x => x.Role)
            .Must(role => IdentityRules.Roles.Contains(role!.Trim(), StringComparer.OrdinalIgnoreCase))
            .When(x => !string.IsNullOrWhiteSpace(x.Role))
            .WithMessage($"Role must be one of: {string.Join(", ", IdentityRules.Roles)}.");

        RuleFor(x => x.Status)
            .Must(status => ListUsersQueryHandler.ParseStatus(status, out _))
            .WithMessage("Status must be 'active' or 'inactive'.");
    }
}

using FluentValidation;

namespace EducationPlatform.Application.Identity.UseCases.Queries.ListTeachers;

/// <summary>The same paging and search limits as the admin user list (005).</summary>
public sealed class ListTeachersQueryValidator : AbstractValidator<ListTeachersQuery>
{
    public ListTeachersQueryValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThan(0);

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, IdentityRules.MaxPageSize);

        RuleFor(x => x.Search)
            .MaximumLength(IdentityRules.MaxSearchLength);
    }
}

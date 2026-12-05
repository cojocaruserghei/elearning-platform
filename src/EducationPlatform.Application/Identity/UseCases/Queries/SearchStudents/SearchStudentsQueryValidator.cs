using EducationPlatform.Application.CourseInvitations;
using FluentValidation;

namespace EducationPlatform.Application.Identity.UseCases.Queries.SearchStudents;

/// <summary>Spec 008 data-model.md "StudentOption": search 3–256 characters after trimming, page size 1–50.</summary>
public sealed class SearchStudentsQueryValidator : AbstractValidator<SearchStudentsQuery>
{
    public SearchStudentsQueryValidator()
    {
        RuleFor(x => x.Search)
            .NotNull()
            .Must(search => search is not null &&
                            search.Trim().Length is >= InvitationRules.MinStudentSearchLength
                                and <= InvitationRules.MaxStudentSearchLength)
            .WithMessage(
                $"Search must be {InvitationRules.MinStudentSearchLength}-{InvitationRules.MaxStudentSearchLength} characters.");

        RuleFor(x => x.PageNumber)
            .GreaterThan(0);

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, InvitationRules.MaxStudentSearchPageSize);
    }
}

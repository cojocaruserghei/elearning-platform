using FluentValidation;

namespace EducationPlatform.Application.CourseInvitations.UseCases.Queries.GetCourseInvitations;

/// <summary>Spec 008 data-model.md "CourseInvitationListItem": page and page size 1–100.</summary>
public sealed class GetCourseInvitationsQueryValidator : AbstractValidator<GetCourseInvitationsQuery>
{
    public GetCourseInvitationsQueryValidator()
    {
        RuleFor(x => x.CourseId).NotEmpty();
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.PageNumber).InclusiveBetween(1, InvitationRules.MaxListPageSize);
        RuleFor(x => x.PageSize).InclusiveBetween(1, InvitationRules.MaxListPageSize);
    }
}

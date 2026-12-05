using FluentValidation;

namespace EducationPlatform.Application.CourseInvitations.UseCases.Commands.SendCourseInvitations;

/// <summary>
/// Spec 008 data-model.md "SendCourseInvitations": no empty GUIDs, entries of at most 320 characters,
/// and 1–50 recipients in all (FR-013). A malformed address is not a validation error: it is reported
/// per row as <c>invalidEmail</c>.
/// </summary>
public sealed class SendCourseInvitationsCommandValidator : AbstractValidator<SendCourseInvitationsCommand>
{
    public SendCourseInvitationsCommandValidator()
    {
        RuleFor(x => x.CourseId)
            .NotEmpty();

        RuleFor(x => x.StudentIds)
            .NotNull();

        RuleFor(x => x.Emails)
            .NotNull();

        RuleForEach(x => x.StudentIds)
            .NotEmpty();

        RuleForEach(x => x.Emails)
            .NotNull()
            .MaximumLength(InvitationRules.MaxRawEmailLength);

        RuleFor(x => (x.StudentIds == null ? 0 : x.StudentIds.Count) + (x.Emails == null ? 0 : x.Emails.Count))
            .InclusiveBetween(1, InvitationRules.MaxRecipientsPerRequest)
            .OverridePropertyName("recipients")
            .WithMessage($"Send 1-{InvitationRules.MaxRecipientsPerRequest} recipients.");
    }
}

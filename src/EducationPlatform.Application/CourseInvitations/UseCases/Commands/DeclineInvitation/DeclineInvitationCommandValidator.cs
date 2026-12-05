using FluentValidation;

namespace EducationPlatform.Application.CourseInvitations.UseCases.Commands.DeclineInvitation;

public sealed class DeclineInvitationCommandValidator : AbstractValidator<DeclineInvitationCommand>
{
    public DeclineInvitationCommandValidator()
    {
        RuleFor(x => x.InvitationId).NotEmpty();
    }
}

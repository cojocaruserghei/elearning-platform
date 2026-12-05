using FluentValidation;

namespace EducationPlatform.Application.CourseInvitations.UseCases.Commands.RevokeCourseInvitation;

public sealed class RevokeCourseInvitationCommandValidator : AbstractValidator<RevokeCourseInvitationCommand>
{
    public RevokeCourseInvitationCommandValidator()
    {
        RuleFor(x => x.CourseId).NotEmpty();
        RuleFor(x => x.InvitationId).NotEmpty();
    }
}

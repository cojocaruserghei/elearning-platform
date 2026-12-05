using FluentValidation;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Commands.SetParticipantMediaPermission;

public sealed class SetParticipantMediaPermissionCommandValidator
    : AbstractValidator<SetParticipantMediaPermissionCommand>
{
    public SetParticipantMediaPermissionCommandValidator()
    {
        RuleFor(command => command.ClassroomId).NotEmpty();
        RuleFor(command => command.ParticipantId).NotEmpty();
    }
}

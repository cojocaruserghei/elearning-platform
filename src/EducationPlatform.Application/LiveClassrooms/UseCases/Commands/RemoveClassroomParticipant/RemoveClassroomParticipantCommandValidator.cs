using FluentValidation;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Commands.RemoveClassroomParticipant;

public sealed class RemoveClassroomParticipantCommandValidator
    : AbstractValidator<RemoveClassroomParticipantCommand>
{
    public RemoveClassroomParticipantCommandValidator()
    {
        RuleFor(command => command.ClassroomId).NotEmpty();
        RuleFor(command => command.ParticipantId).NotEmpty();
    }
}

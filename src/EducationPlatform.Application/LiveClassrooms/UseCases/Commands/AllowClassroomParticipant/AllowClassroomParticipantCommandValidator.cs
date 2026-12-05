using FluentValidation;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Commands.AllowClassroomParticipant;

public sealed class AllowClassroomParticipantCommandValidator
    : AbstractValidator<AllowClassroomParticipantCommand>
{
    public AllowClassroomParticipantCommandValidator()
    {
        RuleFor(command => command.ClassroomId).NotEmpty();
        RuleFor(command => command.ParticipantId).NotEmpty();
    }
}

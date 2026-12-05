using FluentValidation;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Commands.JoinLiveClassroom;

public sealed class JoinLiveClassroomCommandValidator
    : AbstractValidator<JoinLiveClassroomCommand>
{
    public JoinLiveClassroomCommandValidator()
    {
        RuleFor(command => command.ClassroomId)
            .NotEmpty();
    }
}

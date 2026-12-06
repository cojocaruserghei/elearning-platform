using FluentValidation;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Commands.WatchLiveClassroom;

public sealed class WatchLiveClassroomCommandValidator
    : AbstractValidator<WatchLiveClassroomCommand>
{
    public WatchLiveClassroomCommandValidator()
    {
        RuleFor(command => command.ClassroomId)
            .NotEmpty();
    }
}

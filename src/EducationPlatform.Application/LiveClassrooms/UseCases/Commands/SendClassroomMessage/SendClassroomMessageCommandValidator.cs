using FluentValidation;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Commands.SendClassroomMessage;

public sealed class SendClassroomMessageCommandValidator
    : AbstractValidator<SendClassroomMessageCommand>
{
    public SendClassroomMessageCommandValidator()
    {
        RuleFor(command => command.ClassroomId)
            .NotEmpty();

        RuleFor(command => command.Content)
            .NotEmpty()
            .Must(content => !string.IsNullOrWhiteSpace(content))
            .WithMessage("Message content is required.")
            .Must(content => content.Trim().Length <= 2000)
            .WithMessage("Message cannot exceed 2000 characters.");
    }
}

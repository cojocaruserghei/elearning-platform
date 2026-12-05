using FluentValidation;

namespace EducationPlatform.Application.Notifications.UseCases.Commands.MarkNotificationRead;

public sealed class MarkNotificationReadCommandValidator : AbstractValidator<MarkNotificationReadCommand>
{
    public MarkNotificationReadCommandValidator()
    {
        RuleFor(command => command.NotificationId)
            .NotEmpty();
    }
}

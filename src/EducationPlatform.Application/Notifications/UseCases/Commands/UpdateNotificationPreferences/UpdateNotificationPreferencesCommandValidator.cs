using FluentValidation;

namespace EducationPlatform.Application.Notifications.UseCases.Commands.UpdateNotificationPreferences;

public sealed class UpdateNotificationPreferencesCommandValidator
    : AbstractValidator<UpdateNotificationPreferencesCommand>
{
    public UpdateNotificationPreferencesCommandValidator()
    {
        RuleFor(command => command.EmailNotificationsEnabled)
            .NotNull();
    }
}

using FluentValidation;

namespace EducationPlatform.Application.Notifications.UseCases.Commands.SendDailyDigests;

public sealed class SendDailyDigestsCommandValidator : AbstractValidator<SendDailyDigestsCommand>
{
    public SendDailyDigestsCommandValidator()
    {
        RuleFor(command => command.BatchSize)
            .InclusiveBetween(1, 500);
    }
}

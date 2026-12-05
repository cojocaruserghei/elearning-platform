using FluentValidation;

namespace EducationPlatform.Application.Common.Email.UseCases.Commands.QueueTestEmail;

public sealed class QueueTestEmailCommandValidator
    : AbstractValidator<QueueTestEmailCommand>
{
    public const int MaxAddressLength = 256;
    public const int MaxLanguageLength = 35;

    public QueueTestEmailCommandValidator()
    {
        RuleFor(command => command.To)
            .NotEmpty()
            .MaximumLength(MaxAddressLength)
            .EmailAddress();

        RuleFor(command => command.Language)
            .MaximumLength(MaxLanguageLength);
    }
}

using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using FluentValidation;

namespace EducationPlatform.Application.Courses.Questions.UseCases.Commands.AskQuestion;

public sealed class AskQuestionCommandValidator : AbstractValidator<AskQuestionCommand>
{
    public AskQuestionCommandValidator()
    {
        RuleFor(x => x.CourseId).NotEmpty();
        this.AddTextRules(x => x.Text, CourseQuestion.MaxStudentMessageLength);

        When(x => x.Source is not null, () =>
        {
            RuleFor(x => x.Source!.Kind).IsInEnum();
            RuleFor(x => x.Source!.ItemId).NotEmpty();
            RuleFor(x => x.Source!.TimeSeconds)
                .GreaterThanOrEqualTo(0)
                .Must((command, time) => time is null || command.Source!.Kind == QuestionSourceKind.Recording)
                .WithMessage("Only a recording can have a time.");
        });
    }
}

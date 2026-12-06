using FluentValidation;

namespace EducationPlatform.Application.Courses.Faq.UseCases.Commands.AddFaqItem;

public sealed class AddFaqItemCommandValidator : AbstractValidator<AddFaqItemCommand>
{
    public AddFaqItemCommandValidator()
    {
        RuleFor(x => x.CourseId).NotEmpty();
        this.AddQuestionAndAnswerRules(x => x.Question, x => x.Answer);
    }
}

using FluentValidation;

namespace EducationPlatform.Application.Courses.Faq.UseCases.Commands.UpdateFaqItem;

public sealed class UpdateFaqItemCommandValidator : AbstractValidator<UpdateFaqItemCommand>
{
    public UpdateFaqItemCommandValidator()
    {
        RuleFor(x => x.CourseId).NotEmpty();
        RuleFor(x => x.ItemId).NotEmpty();
        this.AddQuestionAndAnswerRules(x => x.Question, x => x.Answer);
    }
}

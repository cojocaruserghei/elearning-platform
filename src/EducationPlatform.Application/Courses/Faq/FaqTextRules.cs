using EducationPlatform.Domain.Entities;
using FluentValidation;

namespace EducationPlatform.Application.Courses.Faq;

/// <summary>data-model.md <c>CourseFaqItem.Question</c> and <c>CourseFaqItem.Answer</c>, after trimming.</summary>
internal static class FaqTextRules
{
    public static void AddQuestionAndAnswerRules<T>(
        this AbstractValidator<T> validator,
        Func<T, string?> question,
        Func<T, string?> answer)
    {
        validator.RuleFor(x => question(x))
            .Must(text => !string.IsNullOrWhiteSpace(text))
            .WithMessage("The question is required.")
            .Must(text => text is null || text.Trim().Length <= CourseFaqItem.MaxQuestionLength)
            .WithMessage($"The question must be at most {CourseFaqItem.MaxQuestionLength} characters.")
            .OverridePropertyName("Question");

        validator.RuleFor(x => answer(x))
            .Must(text => !string.IsNullOrWhiteSpace(text))
            .WithMessage("The answer is required.")
            .Must(text => text is null || text.Trim().Length <= CourseFaqItem.MaxAnswerLength)
            .WithMessage($"The answer must be at most {CourseFaqItem.MaxAnswerLength} characters.")
            .OverridePropertyName("Answer");
    }
}
